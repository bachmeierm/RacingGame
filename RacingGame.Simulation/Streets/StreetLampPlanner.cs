using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Simulation.Streets;

/// <summary>Puts lamps on the sidewalks of a city.</summary>
public static class StreetLampPlanner
{
    // Wider streets have high lamps, the others have lanterns.
    private const float MinWideStreet = 11f;

    // Between two lamps on different sides, in meters along the street.
    private const float LampDistance = 19f;
    private const float LanternDistance = 15f;

    // Leaves room for the corners of the junctions.
    private const float EndDistance = 5f;

    private const float CurbDistance = 0.45f;

    /// <returns>Lamps on alternating sides of every street.</returns>
    public static StandingObject[] Place(StreetNetwork network)
    {
        var result = new List<StandingObject>();

        foreach (var street in network.Streets)
        {
            var samples = street.Road.Samples;
            var isWide = street.Line.Width >= MinWideStreet;
            var kind = isWide ? RoadsideKind.StreetLamp : RoadsideKind.Lantern;
            var length = samples[^1].Distance - 2f * EndDistance;
            var count = Math.Max((int)MathF.Round(length / (isWide ? LampDistance : LanternDistance)), 1);

            for (var i = 0; i < count; i++)
            {
                var distance = EndDistance + length * (i + 0.5f) / count;
                ref readonly var sample = ref samples[(int)(distance / samples[^1].Distance * (samples.Length - 1))];
                result.Add(CreateLamp(sample, kind, isLeft: i % 2 == 0));
            }
        }

        return [.. result];
    }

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
