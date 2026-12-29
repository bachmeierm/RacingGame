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

    // Leaves room for the corners of the junctions.
    private const float EndDistance = 5f;

    private const float CurbDistance = 0.45f;

    // From the lanes to a place that is certainly behind the sidewalk.
    private const float BlockDistance = StreetNetwork.MaxSidewalkWidth + 1f;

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

            var samples = street.Road.Samples;
            ref readonly var middle = ref samples[samples.Length / 2];
            var (left, right) = (GetStyle(network, middle, isLeft: true), GetStyle(network, middle, isLeft: false));
            var length = samples[^1].Distance - 2f * EndDistance;
            var count = Math.Max((int)MathF.Round(length / GetDistance(left, right, street.Line.Width)), 1);

            for (var i = 0; i < count; i++)
            {
                var distance = EndDistance + length * (i + 0.5f) / count;
                ref readonly var sample = ref samples[(int)(distance / samples[^1].Distance * (samples.Length - 1))];
                result.Add(CreateLamp(sample, GetKind(left, right, street.Line.Width), isLeft: i % 2 == 0));
            }
        }

        return [.. result];
    }

    private static BlockStyle? GetStyle(StreetNetwork network, in RoadSample sample, bool isLeft)
    {
        var place = sample.Center - network.Origin +
                    sample.Right * ((sample.Width / 2f + BlockDistance) * (isLeft ? -1f : 1f));

        foreach (var block in network.Blocks)
        {
            if (block.Contains(place.X, place.Z))
            {
                return block.Style;
            }
        }

        return null;
    }

    /// <returns>True if a style is on one side, and nothing else on the other one.</returns>
    private static bool IsOnly(BlockStyle style, BlockStyle? left, BlockStyle? right) =>
        (left ?? right) == style && (right ?? left) == style;

    private static float GetDistance(BlockStyle? left, BlockStyle? right, float width) =>
        IsOnly(BlockStyle.Villas, left, right) ? VillasDistance
        : IsOnly(BlockStyle.Harbor, left, right) ? HarborDistance
        : width >= MinWideStreet ? WideStreetDistance : NarrowStreetDistance;

    private static RoadsideKind GetKind(BlockStyle? left, BlockStyle? right, float width) =>
        IsOnly(BlockStyle.Harbor, left, right) ? RoadsideKind.HarborLamp
        : width >= MinWideStreet ? RoadsideKind.StreetLamp : RoadsideKind.Lantern;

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
