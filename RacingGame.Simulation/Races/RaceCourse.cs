using System.Numerics;
using RacingGame.Simulation.Navigation;

namespace RacingGame.Simulation.Races;

/// <summary>The gates of a race and the shortest route through all of them.</summary>
public sealed class RaceCourse
{
    // Beside the lanes, a car can still pass the gate on the sidewalk, in meters.
    private const float SideMargin = 2f;

    private readonly RaceGate[] gates;
    private readonly float[] distancesToFinish;
    private readonly Dictionary<int, int> nextWays = [];

    /// <param name="map">The streets.</param>
    /// <param name="points">The start, all gates and the finish. The start of a circuit is not repeated.</param>
    /// <param name="lapCount">The number of laps, or 0 if the race is not a circuit.</param>
    /// <exception cref="ArgumentException">
    /// There are too few points, a point is outside of the city, or the route uses a street twice.
    /// </exception>
    public RaceCourse(RoadMap map, ReadOnlySpan<RacePoint> points, int lapCount = 0)
    {
        if (points.Length < 2)
        {
            throw new ArgumentException("A race needs a start and a finish.", nameof(points));
        }

        var isCircuit = lapCount > 0;
        GatesPerLap = isCircuit ? points.Length : points.Length - 1;
        gates = new RaceGate[Math.Max(lapCount, 1) * GatesPerLap + 1];
        distancesToFinish = new float[gates.Length];
        var direction = GetPosition(points[1]) - GetPosition(points[0]);
        gates[0] = CreateGate(map, map.FindFromAbove(GetPosition(points[0]), direction));

        for (var i = 1; i < gates.Length; i++)
        {
            var isFirstLap = i <= GatesPerLap;
            gates[i] = !isFirstLap ? gates[i - GatesPerLap]
                : isCircuit && i == GatesPerLap ? gates[0]
                : CreateGate(map, FindCloser(map, gates[i - 1].Place, GetPosition(points[i])));

            if (isFirstLap)
            {
                AddRoute(map, gates[i - 1].Place.Way, gates[i].Place.Way);
            }

            distancesToFinish[i - 1] = map.GetDistance(gates[i - 1].Place, gates[i].Place);
        }

        for (var i = gates.Length - 2; i >= 0; i--)
        {
            distancesToFinish[i] += distancesToFinish[i + 1];
        }
    }

    /// <summary>The start, all gates and the finish. Those of a circuit are repeated for every lap.</summary>
    public ReadOnlySpan<RaceGate> Gates => gates;

    public int GatesPerLap { get; }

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

    private static WorldPosition GetPosition(RacePoint point) => new(point.X, 0, point.Z);

    /// <returns>The place on the closest street in the direction that is reached first.</returns>
    private static MapPlace FindCloser(RoadMap map, MapPlace from, WorldPosition position)
    {
        var place = map.FindFromAbove(position, Vector3.UnitX);
        var opposite = map.GetOpposite(place);

        return map.GetDistance(from, opposite) < map.GetDistance(from, place) ? opposite : place;
    }

    private static RaceGate CreateGate(RoadMap map, MapPlace place)
    {
        if (!map.IsStreet(place.Way))
        {
            throw new ArgumentException("A race has to stay in the city.", nameof(place));
        }

        var sample = map.Ways[place.Way].GetSample(place.Sample);

        return new RaceGate(place, sample.GetPose(0f), sample.Width / 2f + SideMargin);
    }

    private void AddRoute(RoadMap map, int from, int to)
    {
        for (var way = from; way != to;)
        {
            var next = map.GetNext(way, to);

            if (next == RoadMap.None || !nextWays.TryAdd(way, next))
            {
                throw new ArgumentException("The route of a race must not use a street twice.", nameof(from));
            }

            way = next;
        }
    }
}
