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

    /// <summary>The number of instances that <see cref="WriteInstances"/> writes.</summary>
    public const int InstanceCount = 2 + Vehicle.WheelCount * BoxesPerTire;

    private static readonly Vector3 CabinColor = new(0.05f, 0.06f, 0.08f);
    private static readonly Vector3 TireColor = new(0.09f, 0.09f, 0.1f);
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
        SpringDamping = 4_900f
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
            var tire = instances.Slice(2 + i * BoxesPerTire, BoxesPerTire);
            WriteTire(wheel, vehicle.Settings.WheelRadius, cameraPosition, tire);
        }
    }

    private static void WriteTire(
        in Pose wheel,
        float radius,
        WorldPosition cameraPosition,
        Span<BoxInstance> instances)
    {
        const float angle = MathF.PI / BoxesPerTire;
        var halfSize = new Vector3(TireWidth / 2f, radius, radius * MathF.Tan(angle / 2f));

        for (var i = 0; i < instances.Length; i++)
        {
            var rotation = wheel.Orientation * Quaternion.CreateFromAxisAngle(Vector3.UnitX, i * angle);
            instances[i] = new BoxInstance(wheel.Position - cameraPosition, rotation, halfSize, TireColor);
        }
    }
}
