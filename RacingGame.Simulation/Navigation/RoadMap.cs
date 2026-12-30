using System.Numerics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Navigation;

/// <summary>
/// Knows the shortest way from everywhere to everywhere in the city, and on the road that leads to it. All ways are
/// found once, so looking one up costs next to nothing.
/// </summary>
/// <remarks>Every road has two ways with neighboring indices. A route never turns around within a road.</remarks>
public sealed class RoadMap
{
    /// <summary>The index of no way.</summary>
    public const int None = -1;

    // The same rule as in Street.hlsl, which draws the lanes.
    private const float MinLaneWidth = 3.3f;

    // Finding a place looks at every n-th cross-section first.
    private const int SearchStep = 8;

    // Another road above or below seems this many times further away. The edge of a wide road can be further away from
    // its middle than from the road below it.
    private const float HeightWeight = 3f;

    private readonly MapWay[] ways;
    private readonly int streetWayCount;
    private readonly int[][] waysFrom;

    // For each pair of ways, the first way after the one on the route to the other, and the length of the ways between.
    private readonly short[] next;
    private readonly float[] distances;

    /// <param name="streets">The streets of the city.</param>
    /// <param name="approach">
    /// The road whose end is the first junction of the city, or null without one. It may also start at a junction.
    /// </param>
    /// <param name="approachName">The name of that road.</param>
    public RoadMap(StreetNetwork streets, Road? approach = null, string approachName = "")
    {
        var junctionCount = streets.Junctions.Length;
        var all = new List<MapWay>();

        foreach (var street in streets.Streets)
        {
            Add(street.Road, street.Line.Start, street.Line.End, street.Line.Name, street.Line.IsShortcut);
        }

        streetWayCount = all.Count;

        if (approach != null)
        {
            Add(approach, streets.FindJunction(approach.Samples[0].Center) ?? junctionCount++, 0, approachName);
        }

        ways = [.. all];
        waysFrom =
        [
            .. Enumerable.Range(0, junctionCount).Select(
                junction => Enumerable.Range(0, ways.Length).Where(way => ways[way].Start == junction).ToArray())
        ];
        next = new short[ways.Length * ways.Length];
        distances = new float[ways.Length * ways.Length];
        Array.Fill(next, (short)None);
        Array.Fill(distances, float.PositiveInfinity);

        for (var target = 0; target < ways.Length; target++)
        {
            FindRoutesTo(target);
        }

        void Add(Road road, int start, int end, string name, bool isShortcut = false)
        {
            all.Add(new MapWay(road, IsForward: true, start, end, name, isShortcut));
            all.Add(new MapWay(road, IsForward: false, end, start, name, isShortcut));
        }
    }

    public ReadOnlySpan<MapWay> Ways => ways;

    public int JunctionCount => waysFrom.Length;

    /// <summary>The way of the road that leads to the city, or null without one.</summary>
    public int? Approach => streetWayCount < ways.Length ? streetWayCount : null;

    /// <returns>False for the ways of the road that leads to the city.</returns>
    public bool IsStreet(int way) => way < streetWayCount;

    /// <returns>True if civilians may drive there.</returns>
    public bool IsPublic(int way) => IsStreet(way) && !ways[way].IsShortcut && !IsDeadEnd(way);

    /// <returns>True if the only way on within the city is to turn around at the end.</returns>
    public bool IsDeadEnd(int way)
    {
        foreach (var next in GetWaysAfter(way))
        {
            if (next != GetOpposite(way) && IsStreet(next))
            {
                return false;
            }
        }

        return true;
    }

    /// <returns>The same road in the other direction.</returns>
    public static int GetOpposite(int way) => way ^ 1;

    /// <returns>The number of lanes for each direction on a street.</returns>
    public static int GetLaneCount(float width) => Math.Max((int)(width / 2f / MinLaneWidth), 1);

    /// <returns>The same place seen in the other direction.</returns>
    public MapPlace GetOpposite(MapPlace place) =>
        new(GetOpposite(place.Way), ways[place.Way].SampleCount - 1 - place.Sample);

    /// <returns>All ways that begin at the end of this one, including its opposite.</returns>
    public ReadOnlySpan<int> GetWaysAfter(int way) => waysFrom[ways[way].End];

    /// <returns>
    /// The way to take at the end of a way to reach another one, or <see cref="None"/> without a route.
    /// </returns>
    public int GetNext(int way, int target) => next[way * ways.Length + target];

    /// <returns>The distance to drive in meters, infinite without a route.</returns>
    public float GetDistance(MapPlace from, MapPlace to)
    {
        var start = ways[from.Way].GetSample(from.Sample).Distance;
        var end = ways[to.Way].GetSample(to.Sample).Distance;

        return from.Way == to.Way && end >= start
            ? end - start
            : ways[from.Way].Length - start + distances[from.Way * ways.Length + to.Way] + end;
    }

    /// <summary>Finds the closest road on the level of a place. Does not allocate memory.</summary>
    /// <param name="position">The place.</param>
    /// <param name="direction">The way of the road that fits this direction better is the result.</param>
    public MapPlace Find(WorldPosition position, Vector3 direction) => Find(position, direction, HeightWeight);

    /// <summary>Finds the closest road for a place whose height is not known, like one on a map.</summary>
    /// <param name="position">The place. Its height does not count.</param>
    /// <param name="direction">The way of the road that fits this direction better is the result.</param>
    public MapPlace FindFromAbove(WorldPosition position, Vector3 direction) =>
        Find(position, direction, heightWeight: 0f);

    private MapPlace Find(WorldPosition position, Vector3 direction, float heightWeight)
    {
        var closestWay = 0;
        var closestSample = 0;
        var closestDistance = float.PositiveInfinity;

        for (var way = 0; way < ways.Length; way += 2)
        {
            Search(way, 0, ways[way].SampleCount - 1, SearchStep);
        }

        Search(closestWay, closestSample - SearchStep, closestSample + SearchStep, step: 1);

        var place = new MapPlace(closestWay, closestSample);
        var forward = ways[closestWay].Road.Samples[closestSample].Forward;

        return Vector3.Dot(forward, direction) < 0f ? GetOpposite(place) : place;

        void Search(int way, int first, int last, int step)
        {
            var samples = ways[way].Road.Samples;

            for (var i = Math.Max(first, 0); i <= Math.Min(last, samples.Length - 1); i += step)
            {
                var offset = samples[i].Center - position;
                offset.Y *= heightWeight;
                var distance = offset.LengthSquared();

                if (distance < closestDistance)
                {
                    (closestWay, closestSample, closestDistance) = (way, i, distance);
                }
            }
        }
    }

    /// <summary>Goes backwards from the target, always on from the way with the shortest route.</summary>
    private void FindRoutesTo(int target)
    {
        var open = new PriorityQueue<int, float>();
        open.Enqueue(target, 0f);

        while (open.TryDequeue(out var way, out var distance))
        {
            // The route from a way starts at its end, so its own length does not count.
            var isTarget = way == target && distance == 0f;

            if (!isTarget && distance > distances[way * ways.Length + target])
            {
                continue;
            }

            var length = isTarget ? 0f : distance + ways[way].Length;

            foreach (var opposite in waysFrom[ways[way].Start])
            {
                var before = GetOpposite(opposite);
                var entry = before * ways.Length + target;

                if (opposite != way && length < distances[entry])
                {
                    distances[entry] = length;
                    next[entry] = (short)way;
                    open.Enqueue(before, length);
                }
            }
        }
    }
}
