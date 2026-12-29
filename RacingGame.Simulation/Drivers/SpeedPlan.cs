using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Drivers;

/// <summary>Finds out how fast a car can drive on a line.</summary>
internal static class SpeedPlan
{
    // The share of the weight that must remain on the wheels on a crest.
    private const float MinLoad = 0.4f;

    // The planned speed is 0 on this many points before the end of the line, so that the car stops on it.
    private const int StopPoints = 5;

    /// <summary>Goes backwards from the end, where the car stops, and brakes early enough everywhere.</summary>
    /// <param name="points">The line, whose speeds are replaced.</param>
    /// <param name="vehicle">The car that has to follow the line.</param>
    /// <param name="gripUse">The share of the grip and the brakes to plan with.</param>
    public static void Apply(Span<RacingLinePoint> points, VehicleSettings vehicle, float gripUse)
    {
        var grip = MathF.Min(vehicle.FrontGrip, vehicle.RearGrip) * gripUse;
        var braking = vehicle.BrakingDeceleration * gripUse;
        var speedSquared = 0f;

        foreach (ref var point in points[^Math.Min(StopPoints, points.Length)..])
        {
            point = point with { Speed = 0f };
        }

        for (var i = points.Length - 1 - StopPoints; i >= 0; i--)
        {
            ref var point = ref points[i];
            var step = points[i + 1].Distance - point.Distance;
            var up = point.Up;
            var side = Vector3.Cross(point.Forward, up);
            var load = -Vector3.Dot(PhysicsWorld.Gravity, up);
            var loadChange = Vector3.Dot(point.Curvature, up);
            var sideGravity = Vector3.Dot(PhysicsWorld.Gravity, side);
            var sideCurvature = Vector3.Dot(point.Curvature, side);

            // The tires hold the car as long as |sideCurvature * v² - sideGravity| <= grip * (load + loadChange * v²).
            var limit = float.PositiveInfinity;
            limit = Limit(limit, sideCurvature - grip * loadChange, grip * load + sideGravity);
            limit = Limit(limit, -sideCurvature - grip * loadChange, grip * load - sideGravity);
            limit = Limit(limit, -loadChange, load * (1f - MinLoad));

            var sideForce = sideCurvature * speedSquared - sideGravity;
            var available = grip * (load + loadChange * speedSquared);
            var remaining = MathF.Sqrt(MathF.Max(available * available - sideForce * sideForce, 0f));
            var deceleration = MathF.Min(braking, remaining) - Vector3.Dot(PhysicsWorld.Gravity, point.Forward);

            speedSquared = MathF.Min(limit, speedSquared + 2f * MathF.Max(deceleration, 0f) * step);
            point = point with { Speed = MathF.Sqrt(speedSquared) };
        }

        static float Limit(float limit, float factor, float maximum) =>
            factor > 0f ? MathF.Min(limit, MathF.Max(maximum, 0f) / factor) : limit;
    }
}
