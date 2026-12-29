using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Simulation.Streets;

/// <summary>Puts lamps on the sidewalks of a city. Every style of a block has its own light.</summary>
public static class StreetLampPlanner
{
    // Wider streets have high lamps, the others have lanterns.
    private const float MinWideStreet = 11f;

    // Between two lamps on different sides, in meters along the street.
    private const float WideStreetDistance = 19f;
    private const float NarrowStreetDistance = 15f;
    private const float HarborDistance = 30f;
    private const float VillasDistance = 38f;

    // Lanterns above the street also shine.
    private const float ChinatownDistance = 30f;

    // Leaves room for the corners of the junctions.
    private const float EndDistance = 5f;

    private const float CurbDistance = 0.45f;

    /// <returns>Lamps on alternating sides of every street in the city.</returns>
    public static StandingObject[] Place(StreetNetwork network)
    {
        var result = new List<StandingObject>();

        foreach (var street in network.Streets)
        {
            if (street.IsCountryRoad)
            {
                continue;
            }

            ref readonly var middle = ref street.Road.GetSampleAt(street.Road.Length / 2f);
            var (left, right) = (
                network.GetBlockStyle(middle, isLeft: true), network.GetBlockStyle(middle, isLeft: false));
            var length = street.Road.Length - 2f * EndDistance;
            var count = Math.Max((int)MathF.Round(length / GetDistance(left, right, street.Line.Width)), 1);

            for (var i = 0; i < count; i++)
            {
                ref readonly var sample = ref street.Road.GetSampleAt(EndDistance + length * (i + 0.5f) / count);
                result.Add(CreateLamp(sample, GetKind(left, right, street.Line.Width), isLeft: i % 2 == 0));
            }
        }

        return [.. result];
    }

    /// <returns>True if a style is on one side, and nothing else on the other one.</returns>
    private static bool IsOnly(BlockStyle style, BlockStyle? left, BlockStyle? right) =>
        (left ?? right) == style && (right ?? left) == style;

    private static float GetDistance(BlockStyle? left, BlockStyle? right, float width) =>
        IsOnly(BlockStyle.Villas, left, right) ? VillasDistance
        : IsOnly(BlockStyle.Harbor, left, right) ? HarborDistance
        : IsOnly(BlockStyle.Chinatown, left, right) ? ChinatownDistance
        : width >= MinWideStreet ? WideStreetDistance : NarrowStreetDistance;

    private static RoadsideKind GetKind(BlockStyle? left, BlockStyle? right, float width) =>
        IsOnly(BlockStyle.Harbor, left, right) ? RoadsideKind.HarborLamp
        : width >= MinWideStreet ? RoadsideKind.StreetLamp : RoadsideKind.CityLantern;

    private static StandingObject CreateLamp(in RoadSample sample, RoadsideKind kind, bool isLeft)
    {
        // The arm points over the lanes.
        var front = isLeft ? sample.Right : -sample.Right;
        var center = sample.Center + front * -(sample.Width / 2f + CurbDistance) +
                     Vector3.UnitY * (CurbPoint.CurbHeight + StandingObject.GetHalfSize(kind).Y);

        return new StandingObject(
            kind, new Pose(center, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(front.X, front.Z))));
    }
}
