using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>
/// A rigid body on four sprung wheels. There is no end stop for the springs: when they are compressed too far, the body
/// itself touches the ground.
/// </summary>
public sealed class Vehicle
{
    public const int WheelCount = 4;

    // Limits the forces on surfaces that are nearly parallel to the spring, for example while the vehicle tips over.
    private const float MinAlignment = 0.5f;

    private readonly PhysicsWorld physics;
    private readonly int bodyIndex;
    private readonly Wheel[] wheels;

    internal Vehicle(PhysicsWorld physics, int bodyIndex, VehicleSettings settings)
    {
        this.physics = physics;
        this.bodyIndex = bodyIndex;
        Settings = settings;

        var side = settings.TrackWidth / 2f;
        var axle = settings.Wheelbase / 2f;
        var height = settings.SuspensionMountHeight;

        wheels =
        [
            new Wheel { Mount = new Vector3(-side, height, -axle) },
            new Wheel { Mount = new Vector3(side, height, -axle) },
            new Wheel { Mount = new Vector3(-side, height, axle) },
            new Wheel { Mount = new Vector3(side, height, axle) }
        ];

        PlaceWheels();
    }

    public VehicleSettings Settings { get; }

    public RigidBody Body => physics.Bodies[bodyIndex];

    /// <summary>Places the vehicle without a visible movement in between.</summary>
    public void Reset(in Pose pose, Vector3 velocity)
    {
        physics.ResetBody(bodyIndex, CreateBody(new VehicleStart(Settings, pose, velocity)));
        PlaceWheels();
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

        return body with { Position = body.Position + Vector3.Transform(offset, body.Orientation) };
    }

    internal static RigidBody CreateBody(in VehicleStart start) =>
        new(start.Pose, start.Settings.BodySize / 2f, start.Settings.Mass, start.Settings.BodyFriction)
        {
            LinearVelocity = start.Velocity
        };

    /// <summary>Applies the forces of this step. Must be called before the bodies move.</summary>
    internal void ApplyForces()
    {
        ref var body = ref physics.GetBody(bodyIndex);

        // All wheels see the same state, otherwise the result would depend on their order.
        var start = body;
        var up = Vector3.Transform(Vector3.UnitY, start.Pose.Orientation);

        foreach (ref readonly var wheel in wheels.AsSpan())
        {
            if (wheel.IsGrounded)
            {
                ApplySuspension(ref body, start, wheel, up);
            }
        }
    }

    /// <summary>Finds the surface below the wheels. Must be called after the bodies have moved.</summary>
    internal void UpdateWheels()
    {
        var pose = physics.Bodies[bodyIndex].Pose;
        var down = Vector3.Transform(-Vector3.UnitY, pose.Orientation);

        foreach (ref var wheel in wheels.AsSpan())
        {
            var mount = pose.Position + Vector3.Transform(wheel.Mount, pose.Orientation);
            var maxDistance = Settings.SuspensionLength + Settings.WheelRadius;

            wheel.PreviousSuspensionLength = wheel.SuspensionLength;
            wheel.IsGrounded = physics.TryCastRay(mount, down, maxDistance, out var ground);
            wheel.Ground = ground;
            wheel.SuspensionLength = wheel.IsGrounded
                ? ground.Distance - Settings.WheelRadius
                : Settings.SuspensionLength;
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

    /// <summary>
    /// The wheel has no mass, so the surface pushes along its normal with the force that balances the spring.
    /// </summary>
    private void ApplySuspension(ref RigidBody body, in RigidBody start, in Wheel wheel, Vector3 up)
    {
        var normal = wheel.Ground.Normal;
        var contact = Vector3.Transform(wheel.Mount, start.Pose.Orientation) - up * wheel.Ground.Distance;
        var alignment = MathF.Max(Vector3.Dot(up, normal), MinAlignment);

        var compression = Settings.SuspensionLength - wheel.SuspensionLength;
        var compressionSpeed = -Vector3.Dot(start.GetVelocityAt(contact), normal) / alignment;
        var force = Settings.SpringStiffness * compression + Settings.SpringDamping * compressionSpeed;

        // Springs push the wheel to the ground but cannot pull the vehicle down.
        if (force > 0f)
        {
            body.ApplyImpulse(normal * (force / alignment * PhysicsWorld.TimeStep), contact);
        }
    }
}
