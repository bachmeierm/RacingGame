using RacingGame.Simulation.Navigation;

namespace RacingGame.Simulation.Races;

/// <summary>The gates of a sprint and the shortest route through all of them.</summary>
public sealed class SprintCourse
{
    // Beside the lanes, a car can still pass the gate on the sidewalk, in meters.
    private const float SideMargin = 2f;

    private readonly SprintGate[] gates;
    private readonly float[] distancesToFinish;
    private readonly Dictionary<int, int> nextWays = [];

    /// <param name="map">The streets.</param>
    /// <param name="points">The start, all gates and the finish.</param>
    /// <exception cref="ArgumentException">
    /// There are too few points, a point is outside of the city, or the route uses a street twice.
    /// </exception>
    public SprintCourse(RoadMap map, ReadOnlySpan<SprintPoint> points)
    {
        if (points.Length < 2)
        {
            throw new ArgumentException("A sprint needs a start and a finish.", nameof(points));
        }

        gates = new SprintGate[points.Length];
        distancesToFinish = new float[points.Length];
        var direction = GetPosition(points[1]) - GetPosition(points[0]);
        gates[0] = CreateGate(map, map.Find(GetPosition(points[0]), direction));

        for (var i = 1; i < points.Length; i++)
        {
            var from = gates[i - 1].Place;
            var place = map.Find(GetPosition(points[i]), direction);
            var opposite = map.GetOpposite(place);

            if (map.GetDistance(from, opposite) < map.GetDistance(from, place))
            {
                place = opposite;
            }

            gates[i] = CreateGate(map, place);
            AddRoute(map, from.Way, place.Way);
            distancesToFinish[i - 1] = map.GetDistance(from, place);
        }

        for (var i = points.Length - 2; i >= 0; i--)
        {
            distancesToFinish[i] += distancesToFinish[i + 1];
        }
    }

    /// <summary>The start, all gates and the finish.</summary>
    public ReadOnlySpan<SprintGate> Gates => gates;

    /// <summary>In meters.</summary>
    public float Length => distancesToFinish[0];

    /// <param name="position">The place of a car.</param>
    /// <param name="nextGate">The index of the gate that it has to reach next.</param>
    /// <returns>About how far it is to the finish in meters.</returns>
    public float GetRemaining(WorldPosition position, int nextGate) =>
        (gates[nextGate].Pose.Position - position).Length() + distancesToFinish[nextGate];

    /// <param name="way">A way that leads to a junction.</param>
    /// <param name="next">Receives the way behind the junction.</param>
    /// <returns>False if the way is not a part of the route, or its end.</returns>
    public bool TryGetNext(int way, out int next) => nextWays.TryGetValue(way, out next);

    private static WorldPosition GetPosition(SprintPoint point) => new(point.X, 0, point.Z);

    private static SprintGate CreateGate(RoadMap map, MapPlace place)
    {
        if (!map.IsStreet(place.Way))
        {
            throw new ArgumentException("A sprint has to stay in the city.", nameof(place));
        }

        var sample = map.Ways[place.Way].GetSample(place.Sample);

        return new SprintGate(place, sample.GetPose(0f), sample.Width / 2f + SideMargin);
    }

    private void AddRoute(RoadMap map, int from, int to)
    {
        for (var way = from; way != to;)
        {
            var next = map.GetNext(way, to);

            if (next == RoadMap.None || !nextWays.TryAdd(way, next))
            {
                throw new ArgumentException("The route of a sprint must not use a street twice.", nameof(from));
            }

            way = next;
        }
    }
}
