using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation.Roadside;

/// <summary>Hangs lamps below the ceilings of tunnels.</summary>
public static class TunnelLampPlanner
{
    private const float Distance = 17f;

    // From the portal to the first lamp.
    private const float StartDistance = 6f;

    /// <param name="roads">All roads.</param>
    public static StandingObject[] Place(IEnumerable<Road> roads)
    {
        var result = new List<StandingObject>();

        foreach (var road in roads)
        {
            var next = 0f;
            var isInside = false;

            foreach (ref readonly var sample in road.Samples)
            {
                var wasInside = isInside;
                isInside = sample.Structure == RoadStructure.Tunnel;

                if (isInside && !wasInside)
                {
                    next = sample.Distance + StartDistance;
                }

                if (isInside && sample.Distance >= next)
                {
                    var height = TunnelProfile.Height - StandingObject.GetHalfSize(RoadsideKind.TunnelLamp).Y;
                    result.Add(new StandingObject(RoadsideKind.TunnelLamp, sample.GetPose(height)));
                    next += Distance;
                }
            }
        }

        return [.. result];
    }
}
