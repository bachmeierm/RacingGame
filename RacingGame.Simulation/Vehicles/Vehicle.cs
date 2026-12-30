using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>
/// A rigid body on four sprung wheels. There is no end stop for the springs: when they are compressed too far, the body
/// itself touches the ground.
/// </summary>
/// <remarks>
/// Engine and brakes act directly on the ground, limited by the grip. The wheels do not spin or lock, their rotation is
/// only visible. That includes a burnout, which does not change how the vehicle drives.
/// </remarks>
public sealed class Vehicle
{
    public const int WheelCount = 4;

    /// <summary>The value of <see cref="Gear"/> while driving backwards.</summary>
    public const int ReverseGear = -1;

    // Limits the forces on surfaces that are nearly parallel to the spring, for example while the vehicle tips over.
    private const float MinAlignment = 0.5f;

    // A surface at this angle or steeper to the one before may be the edge of a step, for example of a curb. It only
    // counts after the wheel has moved this far across it in meters, because a tire is wider than such an edge.
    private const float MinEdgeAlignment = 0.8f;
    private const float MinSurfaceWidth = 0.2f;

    /// <summary>
    /// The height of the center of mass above the ground after a reset. The vehicle drops a little, so that it never
    /// starts inside of the ground.
    /// </summary>
    public const float RecoveryHeight = 0.5f;

    // How quickly the drift assist reaches the desired rotation in 1/s, and its limit in rad/s.
    private const float DriftYawRate = 12f;
    private const float MaxDriftYawSpeed = 2.5f;

    // The share of the grip from which on brakes begin to lock a wheel. Only visible, the force stays the same.
    private const float LockingBrakeShare = 0.7f;

    // How fast the rear tires slide over the ground in a burnout with full throttle in m/s, and how quickly they reach
    // that and catch grip again in 1/s.
    private const float BurnoutSpeed = 16f;
    private const float BurnoutRate = 6f;
    private const float MinBurnoutSpeed = 0.1f;

    // Drift assist and boost need this many wheels on the ground.
    private const int MinGroundedWheels = 2;

    private readonly PhysicsWorld physics;
    private readonly int bodyIndex;
    private readonly Steering steering;
    private readonly Drift drift = new();
    private readonly Boost boost = new();
    private readonly AirControl airControl = new();
    private readonly Gearbox gearbox;
    private readonly Wheel[] wheels;
    private Drivetrain drivetrain;
    private float burnoutSpeed;

    internal Vehicle(PhysicsWorld physics, int bodyIndex, VehicleSettings settings)
    {
        this.physics = physics;
        this.bodyIndex = bodyIndex;
        Settings = settings;
        drivetrain = new Drivetrain(settings);
        steering = new Steering(settings);
        gearbox = new Gearbox(settings);
        wheels =
        [
            new Wheel { IsFront = true, IsRight = false },
            new Wheel { IsFront = true, IsRight = true },
            new Wheel { IsFront = false, IsRight = false },
            new Wheel { IsFront = false, IsRight = true }
        ];

        LastFirmPosition = Body.Pose.Position;
        MountWheels();
        PlaceWheels();
    }

    public VehicleSettings Settings { get; private set; }

    /// <summary>The controls for the following steps.</summary>
    public VehicleInput Input { get; set; }

    /// <summary>The factor for the force of the engine. Grip, brakes and boost stay the same.</summary>
    public float EnginePower { get; set; } = 1f;

    /// <summary>The factor for the grip of all tires, less than 1 for damaged ones.</summary>
    public float TireGrip { get; set; } = 1f;

    /// <summary>
    /// The force that slows down each tire relative to its load, in addition to the usual resistance. Damaged tires roll
    /// badly.
    /// </summary>
    public float TireResistance { get; set; }

    /// <summary>
    /// Where the vehicle last stood with all wheels on firm ground, which is the road or the test area.
    /// </summary>
    public WorldPosition LastFirmPosition { get; private set; }

    public RigidBody Body => physics.Bodies[bodyIndex];

    /// <summary>The index in <see cref="GameWorld.Vehicles"/>, whose bodies come first in the physics.</summary>
    public int Index => bodyIndex;

    /// <summary>The speed in m/s, negative while driving backwards.</summary>
    public float ForwardSpeed => Vector3.Dot(Body.LinearVelocity, GetForward(Body.Pose.Orientation));

    /// <summary>Whether the vehicle is part of the world at all.</summary>
    public bool IsActive => !physics.GetBody(bodyIndex).IsDisabled;

    public bool IsDrifting => drift.IsActive;

    public bool IsBoosting => boost.IsActive;

    /// <summary>The stored boost from 0 to 1.</summary>
    public float BoostAmount => boost.Amount;

    /// <summary>From 1, or <see cref="ReverseGear"/>. Does not change how the vehicle drives.</summary>
    public int Gear => gearbox.Gear;

    /// <summary>The speed of the engine in rad/s. Does not change how the vehicle drives.</summary>
    public float EngineSpeed => gearbox.EngineSpeed;

    /// <summary>How far the throttle of the engine is open, from 0 to 1. It closes while the gearbox shifts.</summary>
    public float EngineLoad => gearbox.EngineLoad;

    /// <summary>
    /// The angle from the movement to the direction of the vehicle in radians, positive if it points to the left.
    /// </summary>
    public float SlideAngle => GetSlideAngle(Body);

    /// <summary>Takes the vehicle out of the world until the next <see cref="Reset"/>.</summary>
    public void Deactivate()
    {
        ref var body = ref physics.GetBody(bodyIndex);
        body.IsDisabled = true;
        body.LinearVelocity = Vector3.Zero;
        body.AngularVelocity = Vector3.Zero;

        foreach (ref var wheel in wheels.AsSpan())
        {
            wheel.IsGrounded = false;
        }
    }

    /// <param name="amount">The share of a full boost to add.</param>
    public void AddBoost(float amount) => boost.Add(amount);

    /// <summary>Adds to its movement, in m/s and rad/s.</summary>
    public void Push(Vector3 velocity, Vector3 angularVelocity)
    {
        ref var body = ref physics.GetBody(bodyIndex);
        body.LinearVelocity += velocity;
        body.AngularVelocity += angularVelocity;
    }

    /// <summary>Changes how the vehicle drives without interrupting its movement. Allocates memory.</summary>
    public void ApplySettings(VehicleSettings settings)
    {
        Settings = settings;
        steering.Settings = settings;
        gearbox.Apply(settings);
        drivetrain = new Drivetrain(settings);

        ref var body = ref physics.GetBody(bodyIndex);
        var angularVelocity = body.AngularVelocity;
        body = CreateBody(new VehicleStart(settings, body.Pose, body.LinearVelocity));
        body.AngularVelocity = angularVelocity;

        MountWheels();
        UpdateWheels();
    }

    /// <summary>Places the vehicle without a visible movement in between, also one that was deactivated.</summary>
    public void Reset(in Pose pose, Vector3 velocity)
    {
        physics.ResetBody(bodyIndex, CreateBody(new VehicleStart(Settings, pose, velocity)));
        steering.Reset();
        drift.Reset();
        airControl.Reset();
        gearbox.Reset();
        burnoutSpeed = 0f;
        LastFirmPosition = pose.Position;
        PlaceWheels();
    }

    /// <summary>Puts the vehicle back on its wheels at the <see cref="LastFirmPosition"/>, standing still.</summary>
    public void Recover()
    {
        var pose = Body.Pose;
        var forward = GetForward(pose.Orientation);
        var isVertical = MathF.Abs(forward.Y) > 0.99f;
        var direction = isVertical ? Vector3.Transform(Vector3.UnitY, pose.Orientation) : forward;
        var yaw = MathF.Atan2(-direction.X, -direction.Z);

        var position = LastFirmPosition + new Vector3(0f, RecoveryHeight, 0f);
        Reset(new Pose(position, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw)), Vector3.Zero);
    }

    /// <summary>Finds the hardest contact of the body with the world or another body in the last step.</summary>
    /// <returns>False if at most the wheels touched something.</returns>
    public bool TryGetHardestContact(out SurfaceContact contact) =>
        physics.TryGetHardestContact(bodyIndex, ContactSolver.Anything, out contact);

    /// <summary>Finds the hardest contact with another vehicle in the last step.</summary>
    public bool TryGetContact(Vehicle other, out SurfaceContact contact) =>
        physics.TryGetHardestContact(bodyIndex, other.bodyIndex, out contact);

    /// <summary>Finds the hardest contact of the body with the static world in the last step.</summary>
    public bool TryGetWorldContact(out SurfaceContact contact) =>
        physics.TryGetHardestContact(bodyIndex, ContactSolver.StaticWorld, out contact);

    /// <returns>True if the bodies of both vehicles touched each other in the last step.</returns>
    public bool IsTouching(Vehicle other) => TryGetContact(other, out _);

    /// <param name="wheel">Front left, front right, rear left, rear right.</param>
    /// <returns>How far the spring is compressed in meters, 0 while the wheel is in the air.</returns>
    public float GetCompression(int wheel) => Settings.SuspensionLength - wheels[wheel].SuspensionLength;

    /// <param name="wheel">Front left, front right, rear left, rear right.</param>
    /// <param name="contact">Where the tire touches the ground.</param>
    /// <returns>False while the wheel is in the air.</returns>
    public bool TryGetTireContact(int wheel, out TireContact contact)
    {
        ref readonly var state = ref wheels[wheel];

        if (!state.IsGrounded)
        {
            contact = default;
            return false;
        }

        ref readonly var body = ref physics.GetBody(bodyIndex);
        var offset = GetContact(body, state);
        contact = new TireContact(
            body.Pose.Position + offset,
            state.Ground.Normal,
            body.GetVelocityAt(offset),
            state.SlipSpeed,
            state.Ground.IsLoose);

        return true;
    }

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

    /// <returns>The acceleration in m/s² that the engine alone gives with full throttle at a speed in m/s.</returns>
    internal float GetFullAcceleration(float speed) =>
        drivetrain.GetDemand(new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f), speed).Drive * EnginePower /
        Settings.Mass;

    /// <summary>
    /// Moves the car along a given way instead of where its tires want to go. Must be called again before every step.
    /// It still stands on its springs.
    /// </summary>
    /// <param name="velocity">In m/s. Only its horizontal part matters.</param>
    /// <param name="yawRate">In rad/s, positive to the left.</param>
    internal void Guide(Vector3 velocity, float yawRate)
    {
        ref var body = ref physics.GetBody(bodyIndex);
        body.LinearVelocity = velocity with { Y = body.LinearVelocity.Y };
        body.AngularVelocity = body.AngularVelocity with { Y = yawRate };
    }

    internal static RigidBody CreateBody(in VehicleStart start)
    {
        var settings = start.Settings;

        // The mass reaches at least to the wheels. Wheels far outside of it would have so much leverage that the
        // dampers become unstable.
        var massSize = Vector3.Max(settings.BodySize, new Vector3(settings.TrackWidth, 0f, settings.Wheelbase));

        return new RigidBody(
            start.Pose, settings.CollisionSize / 2f, massSize / 2f, settings.Mass, settings.BodyFriction)
        {
            LinearVelocity = start.Velocity,
            BreaksBarriers = true
        };
    }

    /// <summary>Applies the forces of this step. Must be called before the bodies move.</summary>
    internal void ApplyForces()
    {
        ref var body = ref physics.GetBody(bodyIndex);

        // All wheels see the same state, otherwise the result would depend on their order.
        var start = body;
        var totalLoad = 0f;
        var groundedWheels = 0;

        foreach (ref var wheel in wheels.AsSpan())
        {
            wheel.Load = 0f;
            wheel.SlipSpeed = 0f;

            if (wheel.IsGrounded)
            {
                ApplySuspension(ref body, start, ref wheel);
                totalLoad += wheel.Load;
                groundedWheels++;
            }
        }

        // Without gravity the tires would react one step late, and the vehicle would creep down slopes.
        start.LinearVelocity += PhysicsWorld.Gravity * PhysicsWorld.TimeStep;

        var forward = GetForward(start.Pose.Orientation);
        var forwardSpeed = Vector3.Dot(start.LinearVelocity, forward);
        var isGrounded = groundedWheels >= MinGroundedWheels;

        var slideAngle = GetSlideAngle(start);

        // The brakes hold the vehicle, so the throttle must not reach the ground.
        var input = Input.Burnout ? Input with { Throttle = 0f, Brake = 0f, Handbrake = true, Boost = false } : Input;

        boost.Update(
            Settings,
            input.Boost,
            driftAngle: drift.IsActive && isGrounded ? slideAngle : 0f,
            speed: isGrounded ? forwardSpeed : 0f);

        // The boost includes full throttle.
        input = boost.IsActive ? input with { Throttle = 1f } : input;

        drift.Update(Settings, input, slideAngle, forwardSpeed);
        UpdateSteering(start);
        gearbox.Update(forwardSpeed, Input.Burnout ? Input : input);
        UpdateBurnout();

        var demand = drivetrain.GetDemand(input, forwardSpeed);
        demand = demand with { Drive = demand.Drive * EnginePower };
        var beforeTires = body;

        foreach (ref var wheel in wheels.AsSpan())
        {
            if (wheel.Load > 0f)
            {
                ApplyTire(ref body, start, ref wheel, demand, loadShare: wheel.Load / totalLoad);
                wheel.SlipSpeed = MathF.Max(wheel.SlipSpeed, wheel.IsFront ? 0f : burnoutSpeed);
            }
        }

        if (drift.IsActive && isGrounded)
        {
            AssistDrift(ref body, beforeTires, start);
        }

        if (boost.IsActive && isGrounded)
        {
            var impulse = drivetrain.GetBoostForce(MathF.Abs(forwardSpeed)) * PhysicsWorld.TimeStep;
            body.ApplyImpulse(forward * impulse, Vector3.Zero);
        }

        var isFlying = groundedWheels == 0 && !physics.HasContact(bodyIndex);
        airControl.Update(ref body, Settings, input, isFlying);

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
        var isOnFirmGround = true;

        foreach (ref var wheel in wheels.AsSpan())
        {
            var mount = Vector3.Transform(wheel.Mount, pose.Orientation);
            var maxDistance = Settings.SuspensionLength + Settings.WheelRadius;

            wheel.PreviousSuspensionLength = wheel.SuspensionLength;
            var wasGrounded = wheel.IsGrounded;
            wheel.IsGrounded = physics.TryCastRay(pose.Position + mount, down, maxDistance, out var ground);

            if (wheel.IsGrounded && wasGrounded)
            {
                RollOverEdge(ref wheel, ref ground, body.GetVelocityAt(mount + down * ground.Distance));
            }

            wheel.Ground = ground;
            isOnFirmGround &= wheel.IsGrounded && !ground.IsLoose;
            wheel.SuspensionLength = wheel.IsGrounded
                ? ground.Distance - Settings.WheelRadius
                : Settings.SuspensionLength;

            // Keeps rolling in the air.
            if (wheel.IsGrounded)
            {
                var velocity = body.GetVelocityAt(mount + down * ground.Distance);
                var forward = GetWheelForward(wheel, pose.Orientation);
                var spin = wheel.IsFront ? 0f : burnoutSpeed;
                wheel.RollSpeed = (Vector3.Dot(velocity, forward) + spin) / Settings.WheelRadius;
            }

            wheel.RollAngle = MathF.IEEERemainder(wheel.RollAngle + wheel.RollSpeed * PhysicsWorld.TimeStep, MathF.Tau);
        }

        if (isOnFirmGround)
        {
            LastFirmPosition = pose.Position;
        }
    }

    /// <summary>
    /// A tire is round and soft, so it climbs a step instead of bouncing off its edge. The ray only sees a steep wall,
    /// which would throw the vehicle over.
    /// </summary>
    /// <param name="wheel">A wheel that stood on the ground before.</param>
    /// <param name="ground">The surface below it now. Keeps the direction of the one before while it is an edge.</param>
    /// <param name="velocity">The velocity of the wheel at the ground.</param>
    private static void RollOverEdge(ref Wheel wheel, ref RayHit ground, Vector3 velocity)
    {
        var previous = wheel.Ground.Normal;
        var alignment = Vector3.Dot(ground.Normal, previous);

        // Whatever faces the other way is no edge of a step.
        if (alignment is >= MinEdgeAlignment or <= 0f)
        {
            wheel.EdgeDistance = 0f;
            return;
        }

        var across = Vector3.Normalize(ground.Normal - previous * alignment);
        wheel.EdgeDistance += MathF.Abs(Vector3.Dot(velocity, across)) * PhysicsWorld.TimeStep;

        if (wheel.EdgeDistance < MinSurfaceWidth)
        {
            ground = ground with { Normal = previous };
        }
        else
        {
            wheel.EdgeDistance = 0f;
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
        foreach (ref var wheel in wheels.AsSpan())
        {
            wheel.IsGrounded = false;
        }

        UpdateWheels();

        foreach (ref var wheel in wheels.AsSpan())
        {
            wheel.PreviousSuspensionLength = wheel.SuspensionLength;
        }
    }

    private void UpdateBurnout()
    {
        var target = Input.Burnout ? Input.Throttle * BurnoutSpeed : 0f;
        burnoutSpeed += (target - burnoutSpeed) * BurnoutRate * PhysicsWorld.TimeStep;

        if (target == 0f && burnoutSpeed < MinBurnoutSpeed)
        {
            burnoutSpeed = 0f;
        }
    }

    private void UpdateSteering(in RigidBody start)
    {
        var orientation = start.Pose.Orientation;
        var forward = GetForward(orientation);
        var frontVelocity = start.GetVelocityAt(forward * (Settings.Wheelbase / 2f));
        var right = Vector3.Transform(Vector3.UnitX, orientation);

        steering.Update(
            Input.Steering, Vector3.Dot(frontVelocity, forward), Vector3.Dot(frontVelocity, right), drift);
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
        ref Wheel wheel,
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
        var grip = (wheel.IsFront ? Settings.FrontGrip : Settings.RearGrip) * TireGrip * wheel.Load;
        var resistance = TireResistance * wheel.Load;

        if (wheel.Ground.IsLoose)
        {
            grip *= Settings.LooseGrip;
            resistance += Settings.LooseResistance * wheel.Load;
        }

        var isHandbraked = Input.Handbrake && !wheel.IsFront;

        if (isHandbraked)
        {
            grip *= Settings.HandbrakeGrip;
        }

        var axleShare = wheel.IsFront ? Settings.FrontDriveShare : 1f - Settings.FrontDriveShare;
        var brake = MathF.Min(
            (isHandbraked ? grip : demand.Brake * loadShare) + resistance, MathF.Abs(forwardSpeed) * stoppingForce);
        var drive = isHandbraked ? 0f : demand.Drive * axleShare / 2f;
        var forwardForce = drive - MathF.CopySign(brake, forwardSpeed);

        var slipAngle = MathF.Atan2(MathF.Abs(sideSpeed), MathF.Abs(forwardSpeed));
        var peakSlipAngle = float.DegreesToRadians(Settings.PeakSlipAngleDegrees);
        var lateralShare = Tire.GetLateralShare(slipAngle, peakSlipAngle, Settings.SlidingGrip);
        var lateral = MathF.Min(lateralShare * grip, MathF.Abs(sideSpeed) * stoppingForce);
        var sideForce = -MathF.CopySign(lateral, sideSpeed);

        wheel.SlipSpeed = GetSlipSpeed(forwardSpeed, sideSpeed, peakSlipAngle, brakeShare: brake / grip);

        // Both directions share the same grip.
        var total = MathF.Sqrt(forwardForce * forwardForce + sideForce * sideForce);
        var impulseScale = (total > grip ? grip / total : 1f) * PhysicsWorld.TimeStep;

        var up = Vector3.Transform(Vector3.UnitY, start.Pose.Orientation);
        var sideContact = contact - up * (Vector3.Dot(contact, up) * Settings.LateralForceHeight);

        body.ApplyImpulse(forward * (forwardForce * impulseScale), contact);
        body.ApplyImpulse(side * (sideForce * impulseScale), sideContact);
    }

    /// <summary>
    /// Estimates how fast the rubber slides, because the wheels themselves never lock. Up to the angle with the most
    /// grip, a tire only bends.
    /// </summary>
    private static float GetSlipSpeed(float forwardSpeed, float sideSpeed, float peakSlipAngle, float brakeShare)
    {
        var bending = MathF.Tan(peakSlipAngle) * MathF.Abs(forwardSpeed);
        var sideSlip = MathF.Max(MathF.Abs(sideSpeed) - bending, 0f);
        var locking = Math.Clamp((brakeShare - LockingBrakeShare) / (1f - LockingBrakeShare), 0f, 1f);
        var forwardSlip = locking * MathF.Abs(forwardSpeed);

        return MathF.Sqrt(sideSlip * sideSlip + forwardSlip * forwardSlip);
    }

    /// <summary>
    /// Turns the vehicle to the slide angle that the driver wants. Replaces the rotation that the tires cause, because
    /// they would either straighten the vehicle or spin it around.
    /// </summary>
    /// <param name="body">Receives the rotation.</param>
    /// <param name="beforeTires">The body before the forces of the tires.</param>
    /// <param name="start">The body at the start of the step.</param>
    private void AssistDrift(ref RigidBody body, in RigidBody beforeTires, in RigidBody start)
    {
        var up = Vector3.Transform(Vector3.UnitY, start.Pose.Orientation);
        var velocity = start.LinearVelocity - up * Vector3.Dot(start.LinearVelocity, up);

        // The tires bend the path of the vehicle. It has to turn at the same speed to keep its slide angle.
        var tireAcceleration = (body.LinearVelocity - beforeTires.LinearVelocity) / PhysicsWorld.TimeStep;
        var pathYawSpeed = Vector3.Dot(Vector3.Cross(velocity, tireAcceleration), up) / velocity.LengthSquared();
        var correction = (drift.TargetAngle - GetSlideAngle(start)) * drift.Rate;
        var desired = pathYawSpeed + Math.Clamp(correction, -MaxDriftYawSpeed, MaxDriftYawSpeed);

        var before = Vector3.Dot(beforeTires.AngularVelocity, up);
        var withTires = Vector3.Dot(body.AngularVelocity, up);
        var assisted = before + (desired - before) * DriftYawRate * PhysicsWorld.TimeStep;

        body.AngularVelocity += up * ((assisted - withTires) * Settings.DriftAssist);
    }

    private static float GetSlideAngle(in RigidBody body)
    {
        var velocity = Vector3.Transform(body.LinearVelocity, Quaternion.Conjugate(body.Pose.Orientation));
        return MathF.Atan2(velocity.X, -velocity.Z);
    }

    /// <returns>The point where the wheel touches the surface, relative to the center of mass.</returns>
    private static Vector3 GetContact(in RigidBody body, in Wheel wheel) =>
        Vector3.Transform(wheel.Mount - new Vector3(0f, wheel.Ground.Distance, 0f), body.Pose.Orientation);
}
