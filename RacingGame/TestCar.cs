using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>The settings of the test car and its look, assembled from boxes.</summary>
internal static class TestCar
{
    // A tire is a prism with twice as many sides as boxes: each box contributes two opposite sides.
    private const int BoxesPerTire = 6;
    private const float TireWidth = 0.24f;
    private const int BoxesPerWheel = BoxesPerTire + 1;

    /// <summary>The number of instances that <see cref="WriteInstances"/> writes.</summary>
    public const int InstanceCount = 2 + Vehicle.WheelCount * BoxesPerWheel;

    private static readonly Vector3 CabinColor = new(0.05f, 0.06f, 0.08f);
    private static readonly Vector3 TireColor = new(0.09f, 0.09f, 0.1f);
    private static readonly Vector3 RimColor = new(0.6f, 0.62f, 0.65f);
    private static readonly Vector3 CabinSize = new(1.4f, 0.45f, 1.9f);

    /// <summary>The start values from docs/milestones/M1-testfahrt.md.</summary>
    public static VehicleSettings Settings { get; } = new()
    {
        Mass = 1300f,
        BodySize = new Vector3(1.8f, 0.7f, 4.2f),
        BodyFriction = 0.4f,
        Wheelbase = 2.6f,
        TrackWidth = 1.6f,
        WheelRadius = 0.33f,
        SuspensionMountHeight = 0.07f,
        SuspensionLength = 0.3f,
        SpringStiffness = 51_000f,
        SpringDamping = 4_900f,
        AccelerationTime = 4f,
        TopSpeedKmh = 250f,
        ReverseTopSpeedKmh = 50f,
        BrakingDistance = 35f,
        CoastingDeceleration = 1f,
        FrontDriveShare = 0f,
        FrontGrip = 1.4f,
        RearGrip = 1.55f,
        PeakSlipAngleDegrees = 8f,
        SlidingGrip = 0.8f,
        LateralForceHeight = 0.5f,
        MaxSteeringAngleDegrees = 35f,
        SteeringRate = 5f
    };

    /// <param name="vehicle">The vehicle to draw.</param>
    /// <param name="color">The color of the body.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="instances">Receives <see cref="InstanceCount"/> boxes.</param>
    public static void WriteInstances(
        Vehicle vehicle,
        Vector3 color,
        WorldPosition cameraPosition,
        float interpolationAmount,
        Span<BoxInstance> instances)
    {
        var body = vehicle.GetInterpolatedPose(interpolationAmount);
        var bodyPosition = body.Position - cameraPosition;
        var bodyHalfSize = vehicle.Settings.BodySize / 2f;
        var cabinOffset = new Vector3(0f, bodyHalfSize.Y + CabinSize.Y / 2f, 0.2f);

        instances[0] = new BoxInstance(bodyPosition, body.Orientation, bodyHalfSize, color);
        instances[1] = new BoxInstance(
            bodyPosition + Vector3.Transform(cabinOffset, body.Orientation),
            body.Orientation,
            CabinSize / 2f,
            CabinColor);

        for (var i = 0; i < Vehicle.WheelCount; i++)
        {
            var wheel = vehicle.GetInterpolatedWheelPose(i, interpolationAmount);
            var boxes = instances.Slice(2 + i * BoxesPerWheel, BoxesPerWheel);
            WriteWheel(wheel, vehicle.Settings.WheelRadius, cameraPosition, boxes);
        }
    }

    private static void WriteWheel(
        in Pose wheel,
        float radius,
        WorldPosition cameraPosition,
        Span<BoxInstance> instances)
    {
        const float angle = MathF.PI / BoxesPerTire;
        var halfSize = new Vector3(TireWidth / 2f, radius, radius * MathF.Tan(angle / 2f));

        var position = wheel.Position - cameraPosition;

        for (var i = 0; i < BoxesPerTire; i++)
        {
            var rotation = wheel.Orientation * Quaternion.CreateFromAxisAngle(Vector3.UnitX, i * angle);
            instances[i] = new BoxInstance(position, rotation, halfSize, TireColor);
        }

        // A bar across the tire shows how fast it rolls.
        var rimHalfSize = new Vector3(TireWidth / 2f + 0.01f, radius * 0.65f, radius * 0.15f);
        instances[BoxesPerTire] = new BoxInstance(position, wheel.Orientation, rimHalfSize, RimColor);
    }
}
