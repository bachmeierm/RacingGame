namespace RacingGame.Simulation.Navigation;

/// <summary>
/// The shortest route from a place through one or more targets, to be shown on a map. Does not allocate once it is
/// created.
/// </summary>
/// <param name="map">The streets.</param>
public sealed class MapRoute(RoadMap map)
{
    private const int MaxLegs = 256;

    private readonly RouteLeg[] legs = new RouteLeg[MaxLegs];
    private int count;
    private MapPlace end;

    /// <summary>The streets in the order in which they are driven. Empty without a route.</summary>
    public ReadOnlySpan<RouteLeg> Legs => legs.AsSpan(0, count);

    public void Clear() => count = 0;

    /// <summary>Begins a new route.</summary>
    /// <param name="start">Where it starts. The driver may turn around there.</param>
    /// <param name="target">Where it leads.</param>
    public void Start(MapPlace start, MapPlace target)
    {
        count = 0;
        var opposite = map.GetOpposite(start);
        end = map.GetDistance(opposite, target) < map.GetDistance(start, target) ? opposite : start;
        Continue(target);
    }

    /// <summary>Leads the route on to another target.</summary>
    public void Continue(MapPlace target)
    {
        if (float.IsInfinity(map.GetDistance(end, target)))
        {
            return;
        }

        var (way, first) = (end.Way, end.Sample);

        // The way of the target may lead there directly, or only after a loop.
        while (way != target.Way || first > target.Sample)
        {
            Add(new RouteLeg(way, first, map.Ways[way].SampleCount - 1));
            way = map.GetNext(way, target.Way);
            first = 0;
        }

        Add(new RouteLeg(way, first, target.Sample));
        end = target;
    }

    private void Add(RouteLeg leg)
    {
        if (count == MaxLegs)
        {
            throw new InvalidOperationException($"A route can have at most {MaxLegs} parts.");
        }

        legs[count++] = leg;
    }
}
