using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>
/// A rigid body on four sprung wheels. There is no end stop for the springs: when they are compressed too far, the body
/// itself touches the ground.
/// </summary>
/// <remarks>
/// Engine and brakes act directly on the ground, limited by the grip. The wheels do not spin or lock, their rotation is
/// only visible.
/// </remarks>
public sealed class Vehicle
{
    public const int WheelCount = 4;

    // Limits the forces on surfaces that are nearly parallel to the spring, for example while the vehicle tips over.
    private const float MinAlignment = 0.5f;

    private const float RecoveryHeight = 0.5f;

    private readonly PhysicsWorld physics;
    private readonly int bodyIndex;
    private readonly Steering steering;
    private readonly Wheel[] wheels;
    private Drivetrain drivetrain;

    internal Vehicle(PhysicsWorld physics, int bodyIndex, VehicleSettings settings)
    {
        this.physics = physics;
        this.bodyIndex = bodyIndex;
        Settings = settings;
        drivetrain = new Drivetrain(settings);
        steering = new Steering(settings);
        wheels =
        [
            new Wheel { IsFront = true, IsRight = false },
            new Wheel { IsFront = true, IsRight = true },
            new Wheel { IsFront = false, IsRight = false },
            new Wheel { IsFront = false, IsRight = true }
        ];

        MountWheels();

        PlaceWheels();
    }

    public VehicleSettings Settings { get; private set; }

    /// <summary>The controls for the following steps.</summary>
    public VehicleInput Input { get; set; }

    public RigidBody Body => physics.Bodies[bodyIndex];

    /// <summary>The speed in m/s, negative while driving backwards.</summary>
    public float ForwardSpeed => Vector3.Dot(Body.LinearVelocity, GetForward(Body.Pose.Orientation));

    /// <summary>Changes how the vehicle drives without interrupting its movement. Allocates memory.</summary>
    public void ApplySettings(VehicleSettings settings)
    {
        Settings = settings;
        steering.Settings = settings;
        drivetrain = new Drivetrain(settings);

        ref var body = ref physics.GetBody(bodyIndex);
        var angularVelocity = body.AngularVelocity;
        body = CreateBody(new VehicleStart(settings, body.Pose, body.LinearVelocity));
        body.AngularVelocity = angularVelocity;

        MountWheels();
        UpdateWheels();
    }

    /// <summary>Places the vehicle without a visible movement in between.</summary>
    public void Reset(in Pose pose, Vector3 velocity)
    {
        physics.ResetBody(bodyIndex, CreateBody(new VehicleStart(Settings, pose, velocity)));
        steering.Reset();
        PlaceWheels();
    }

    /// <summary>Puts the vehicle back on its wheels at the same place, standing still.</summary>
    public void Recover()
    {
        var pose = Body.Pose;
        var forward = GetForward(pose.Orientation);
        var isVertical = MathF.Abs(forward.Y) > 0.99f;
        var direction = isVertical ? Vector3.Transform(Vector3.UnitY, pose.Orientation) : forward;
        var yaw = MathF.Atan2(-direction.X, -direction.Z);

        var position = pose.Position + new Vector3(0f, RecoveryHeight, 0f);
        Reset(new Pose(position, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw)), Vector3.Zero);
    }

    /// <param name="wheel">Front left, front right, rear left, rear right.</param>
    /// <returns>How far the spring is compressed in meters, 0 while the wheel is in the air.</returns>
    public float GetCompression(int wheel) => Settings.SuspensionLength - wheels[wheel].SuspensionLength;

    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedPose(float amount) => physics.GetInterpolatedPose(bodyIndex, amount);

    /// <param name="wheel">Front left, front right, rear left, rear right.</param>
    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedWheelPose(int wheel, float amount)
    {
        ref readonly var state = ref wheels[wheel];
        var body = GetInterpolatedPose(amount);
        var length = float.Lerp(state.PreviousSuspensionLength, state.SuspensionLength, amount);
        var offset = state.Mount - new Vector3(0f, length, 0f);
        var steeringAngle = state.IsFront ? float.Lerp(steering.PreviousAngle, steering.Angle, amount) : 0f;
        var rollAngle = state.RollAngle - state.RollSpeed * PhysicsWorld.TimeStep * (1f - amount);

        // Turning right and rolling forwards are both negative rotations.
        var orientation = body.Orientation * Quaternion.CreateFromYawPitchRoll(-steeringAngle, -rollAngle, 0f);

        return new Pose(body.Position + Vector3.Transform(offset, body.Orientation), orientation);
    }

    internal static RigidBody CreateBody(in VehicleStart start)
    {
        var settings = start.Settings;

        // The mass reaches at least to the wheels. Wheels far outside of it would have so much leverage that the
        // dampers become unstable.
        var massSize = Vector3.Max(settings.BodySize, new Vector3(settings.TrackWidth, 0f, settings.Wheelbase));

        return new RigidBody(
            start.Pose, settings.BodySize / 2f, massSize / 2f, settings.Mass, settings.BodyFriction)
        {
            LinearVelocity = start.Velocity
        };
    }

    /// <summary>Applies the forces of this step. Must be called before the bodies move.</summary>
    internal void ApplyForces()
    {
        ref var body = ref physics.GetBody(bodyIndex);

        // All wheels see the same state, otherwise the result would depend on their order.
        var start = body;
        var totalLoad = 0f;

        foreach (ref var wheel in wheels.AsSpan())
        {
            wheel.Load = 0f;

            if (wheel.IsGrounded)
            {
                ApplySuspension(ref body, start, ref wheel);
                totalLoad += wheel.Load;
            }
        }

        // Without gravity the tires would react one step late, and the vehicle would creep down slopes.
        start.LinearVelocity += PhysicsWorld.Gravity * PhysicsWorld.TimeStep;

        UpdateSteering(start);
        var forwardSpeed = Vector3.Dot(start.LinearVelocity, GetForward(start.Pose.Orientation));
        var demand = drivetrain.GetDemand(Input, forwardSpeed);

        foreach (ref readonly var wheel in wheels.AsSpan())
        {
            if (wheel.Load > 0f)
            {
                ApplyTire(ref body, start, wheel, demand, loadShare: wheel.Load / totalLoad);
            }
        }

        var speed = start.LinearVelocity.Length();

        if (speed > 0f)
        {
            var drag = start.LinearVelocity * (-drivetrain.GetDrag(speed) / speed);
            body.ApplyImpulse(drag * PhysicsWorld.TimeStep, Vector3.Zero);
        }
    }

    /// <summary>Finds the surface below the wheels. Must be called after the bodies have moved.</summary>
    internal void UpdateWheels()
    {
        ref readonly var body = ref physics.GetBody(bodyIndex);
        var pose = body.Pose;
        var down = Vector3.Transform(-Vector3.UnitY, pose.Orientation);

        foreach (ref var wheel in wheels.AsSpan())
        {
            var mount = Vector3.Transform(wheel.Mount, pose.Orientation);
            var maxDistance = Settings.SuspensionLength + Settings.WheelRadius;

            wheel.PreviousSuspensionLength = wheel.SuspensionLength;
            wheel.IsGrounded = physics.TryCastRay(pose.Position + mount, down, maxDistance, out var ground);
            wheel.Ground = ground;
            wheel.SuspensionLength = wheel.IsGrounded
                ? ground.Distance - Settings.WheelRadius
                : Settings.SuspensionLength;

            // Keeps rolling in the air.
            if (wheel.IsGrounded)
            {
                var velocity = body.GetVelocityAt(mount + down * ground.Distance);
                var forward = GetWheelForward(wheel, pose.Orientation);
                wheel.RollSpeed = Vector3.Dot(velocity, forward) / Settings.WheelRadius;
            }

            wheel.RollAngle = MathF.IEEERemainder(wheel.RollAngle + wheel.RollSpeed * PhysicsWorld.TimeStep, MathF.Tau);
        }
    }

    private static Vector3 GetForward(Quaternion orientation) => Vector3.Transform(-Vector3.UnitZ, orientation);

    private Vector3 GetWheelForward(in Wheel wheel, Quaternion orientation)
    {
        if (!wheel.IsFront)
        {
            return GetForward(orientation);
        }

        var (sine, cosine) = MathF.SinCos(steering.Angle);
        return Vector3.Transform(new Vector3(sine, 0f, -cosine), orientation);
    }

    private void MountWheels()
    {
        foreach (ref var wheel in wheels.AsSpan())
        {
            wheel.Mount = new Vector3(
                Settings.TrackWidth / 2f * (wheel.IsRight ? 1f : -1f),
                Settings.SuspensionMountHeight,
                Settings.Wheelbase / 2f * (wheel.IsFront ? -1f : 1f));
        }
    }

    private void PlaceWheels()
    {
        UpdateWheels();

        foreach (ref var wheel in wheels.AsSpan())
        {
            wheel.PreviousSuspensionLength = wheel.SuspensionLength;
        }
    }

    private void UpdateSteering(in RigidBody start)
    {
        var orientation = start.Pose.Orientation;
        var forward = GetForward(orientation);
        var frontVelocity = start.GetVelocityAt(forward * (Settings.Wheelbase / 2f));
        var right = Vector3.Transform(Vector3.UnitX, orientation);

        steering.Update(Input.Steering, Vector3.Dot(frontVelocity, forward), Vector3.Dot(frontVelocity, right));
    }

    /// <summary>
    /// The wheel has no mass, so the surface pushes along its normal with the force that balances the spring.
    /// </summary>
    private void ApplySuspension(ref RigidBody body, in RigidBody start, ref Wheel wheel)
    {
        var up = Vector3.Transform(Vector3.UnitY, start.Pose.Orientation);
        var normal = wheel.Ground.Normal;
        var contact = GetContact(start, wheel);
        var alignment = MathF.Max(Vector3.Dot(up, normal), MinAlignment);

        var compression = Settings.SuspensionLength - wheel.SuspensionLength;
        var compressionSpeed = -Vector3.Dot(start.GetVelocityAt(contact), normal) / alignment;
        var force = Settings.SpringStiffness * compression + Settings.SpringDamping * compressionSpeed;

        // Springs push the wheel to the ground but cannot pull the vehicle down.
        wheel.Load = MathF.Max(force, 0f) / alignment;
        body.ApplyImpulse(normal * (wheel.Load * PhysicsWorld.TimeStep), contact);
    }

    /// <param name="body">Receives the force.</param>
    /// <param name="start">The body at the start of the step.</param>
    /// <param name="wheel">A wheel with load.</param>
    /// <param name="demand">The forces of engine and brakes for all wheels.</param>
    /// <param name="loadShare">The part of the vehicle that rests on this wheel.</param>
    private void ApplyTire(
        ref RigidBody body,
        in RigidBody start,
        in Wheel wheel,
        in WheelDemand demand,
        float loadShare)
    {
        var normal = wheel.Ground.Normal;
        var wheelForward = GetWheelForward(wheel, start.Pose.Orientation);
        var side = Vector3.Normalize(Vector3.Cross(wheelForward, normal));
        var forward = Vector3.Cross(normal, side);

        var contact = GetContact(start, wheel);
        var velocity = start.GetVelocityAt(contact);
        var forwardSpeed = Vector3.Dot(velocity, forward);
        var sideSpeed = Vector3.Dot(velocity, side);

        // More force than this would not stop the movement but reverse it.
        var stoppingForce = Settings.Mass * loadShare / PhysicsWorld.TimeStep;
        var grip = (wheel.IsFront ? Settings.FrontGrip : Settings.RearGrip) * wheel.Load;

        var axleShare = wheel.IsFront ? Settings.FrontDriveShare : 1f - Settings.FrontDriveShare;
        var brake = MathF.Min(demand.Brake * loadShare, MathF.Abs(forwardSpeed) * stoppingForce);
        var forwardForce = demand.Drive * axleShare / 2f - MathF.CopySign(brake, forwardSpeed);

        var slipAngle = MathF.Atan2(MathF.Abs(sideSpeed), MathF.Abs(forwardSpeed));
        var peakSlipAngle = float.DegreesToRadians(Settings.PeakSlipAngleDegrees);
        var lateralShare = Tire.GetLateralShare(slipAngle, peakSlipAngle, Settings.SlidingGrip);
        var lateral = MathF.Min(lateralShare * grip, MathF.Abs(sideSpeed) * stoppingForce);
        var sideForce = -MathF.CopySign(lateral, sideSpeed);

        // Both directions share the same grip.
        var total = MathF.Sqrt(forwardForce * forwardForce + sideForce * sideForce);
        var impulseScale = (total > grip ? grip / total : 1f) * PhysicsWorld.TimeStep;

        var up = Vector3.Transform(Vector3.UnitY, start.Pose.Orientation);
        var sideContact = contact - up * (Vector3.Dot(contact, up) * Settings.LateralForceHeight);

        body.ApplyImpulse(forward * (forwardForce * impulseScale), contact);
        body.ApplyImpulse(side * (sideForce * impulseScale), sideContact);
    }

    /// <returns>The point where the wheel touches the surface, relative to the center of mass.</returns>
    private static Vector3 GetContact(in RigidBody body, in Wheel wheel) =>
        Vector3.Transform(wheel.Mount - new Vector3(0f, wheel.Ground.Distance, 0f), body.Pose.Orientation);
}
