using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Simulation.Streets;

/// <summary>Puts a traffic light at the end of every street that leads to a large junction.</summary>
public static class TrafficLightPlanner
{
    private const int MinArmCount = 3;

    // A junction is large if this many streets have at least this width in meters.
    private const int MinWideCount = 2;
    private const float MinWideStreet = 14f;

    // Alleys have none, like they have no markings.
    private const float MinWidth = 9f;

    // Beside the line where cars stop, which Street.hlsl draws.
    private const float EndDistance = 4.4f;
    private const float CurbDistance = 0.45f;

    public static StandingObject[] Place(StreetNetwork network)
    {
        var result = new List<StandingObject>();

        foreach (var junction in network.Junctions)
        {
            if (!IsLarge(network, junction))
            {
                continue;
            }

            foreach (var arm in junction.Arms)
            {
                var street = network.Streets[arm.Street];

                if (!street.IsCountryRoad && !street.Line.IsShortcut && street.Line.Width >= MinWidth)
                {
                    result.Add(Create(street, arm.IsStart));
                }
            }
        }

        return [.. result];
    }

    private static bool IsLarge(StreetNetwork network, StreetJunction junction) =>
        junction.Arms.Count(arm => !network.Streets[arm.Street].Line.IsShortcut) >= MinArmCount &&
        junction.Arms.Count(arm => network.Streets[arm.Street].Line.Width >= MinWideStreet) >= MinWideCount;

    /// <summary>The light stands on the right of the cars that drive to the junction. Its arm is above them.</summary>
    private static StandingObject Create(Street street, bool isStart)
    {
        const RoadsideKind kind = RoadsideKind.TrafficLight;
        ref readonly var sample = ref street.Road.GetSampleAt(
            isStart ? EndDistance : street.Road.Length - EndDistance);
        var right = isStart ? -sample.Right : sample.Right;
        var center = sample.Center + right * (sample.Width / 2f + CurbDistance) +
                     Vector3.UnitY * (CurbPoint.CurbHeight + StandingObject.GetHalfSize(kind).Y);

        return new StandingObject(
            kind, new Pose(center, Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-right.X, -right.Z))));
    }
}
