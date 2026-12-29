using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>The look of the test car, assembled from boxes.</summary>
internal static class TestCar
{
    // A tire is a prism with twice as many sides as boxes: each box contributes two opposite sides.
    private const int BoxesPerTire = 6;
    private const float TireWidth = 0.24f;
    private const int BoxesPerWheel = BoxesPerTire + 1;
    private const int LampCount = 4;

    /// <summary>The number of instances that <see cref="WriteInstances"/> writes.</summary>
    public const int InstanceCount = 2 + LampCount + Vehicle.WheelCount * BoxesPerWheel;

    private static readonly Vector3 CabinColor = new(0.05f, 0.06f, 0.08f);
    private static readonly Vector3 TireColor = new(0.09f, 0.09f, 0.1f);
    private static readonly Vector3 RimColor = new(0.6f, 0.62f, 0.65f);
    private static readonly Vector3 CabinSize = new(1.4f, 0.45f, 1.9f);

    private static readonly Vector3 LampHalfSize = new(0.2f, 0.06f, 0.02f);
    private static readonly Vector3 HeadlampColor = new(0.7f, 0.7f, 0.7f);
    private static readonly Vector3 HeadlampGlow = new Vector3(1f, 0.92f, 0.78f) * 12f;
    private static readonly Vector3 TaillampColor = new(0.25f, 0.01f, 0.01f);
    private static readonly Vector3 TaillampGlow = new Vector3(1f, 0.03f, 0.02f) * 1.2f;

    /// <param name="vehicle">The vehicle to draw.</param>
    /// <param name="color">The color of the body.</param>
    /// <param name="hasLights">Whether the lamps are on.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <param name="instances">Receives <see cref="InstanceCount"/> boxes.</param>
    public static void WriteInstances(
        Vehicle vehicle,
        Vector3 color,
        bool hasLights,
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
        WriteLamps(vehicle, hasLights, bodyPosition, body.Orientation, instances.Slice(2, LampCount));

        for (var i = 0; i < Vehicle.WheelCount; i++)
        {
            var wheel = vehicle.GetInterpolatedWheelPose(i, interpolationAmount);
            var boxes = instances.Slice(2 + LampCount + i * BoxesPerWheel, BoxesPerWheel);
            WriteWheel(wheel, vehicle.Settings.WheelRadius, cameraPosition, boxes);
        }
    }

    private static void WriteLamps(
        Vehicle vehicle,
        bool areOn,
        Vector3 bodyPosition,
        Quaternion orientation,
        Span<BoxInstance> instances)
    {
        var bodyHalfSize = vehicle.Settings.BodySize / 2f;
        var headlampGlow = areOn ? HeadlampGlow : Vector3.Zero;
        var taillampGlow = areOn ? TaillampGlow * CarLights.GetTaillightFactor(vehicle) : Vector3.Zero;

        for (var i = 0; i < LampCount; i++)
        {
            var isFront = i < LampCount / 2;
            var offset = new Vector3(
                (i % 2 == 0 ? -1f : 1f) * (bodyHalfSize.X - LampHalfSize.X - 0.05f),
                bodyHalfSize.Y * 0.4f,
                isFront ? -bodyHalfSize.Z : bodyHalfSize.Z);

            instances[i] = new BoxInstance(
                bodyPosition + Vector3.Transform(offset, orientation),
                orientation,
                LampHalfSize,
                isFront ? HeadlampColor : TaillampColor) with
            {
                Emission = isFront ? headlampGlow : taillampGlow
            };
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
