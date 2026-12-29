using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Navigation;

/// <summary>
/// The line of a car through the city. It grows in front of the car and vanishes behind it, so it never ends and needs
/// a fixed amount of memory.
/// </summary>
public sealed class RouteLine : IDrivingLine
{
    private const int Capacity = 320;
    private const float PointDistance = 2f;
    private const float MinPointDistance = 1f;
    private const int PointsBehind = 8;

    // The line grows by this many meters at once, because its speeds have to be planned again every time.
    private const float GrowthLength = 40f;

    // Below this angle in radians, a turn is as good as straight.
    private const float StraightAngle = 0.01f;

    // The space between the car and the curb at the corner of a junction in meters.
    private const float CurbGap = 0.5f;

    // Marks the points of a turn between two ways in their places.
    private const int InTurn = -1;

    private readonly RoadMap map;
    private readonly VehicleSettings vehicle;
    private readonly RouteStyle style;
    private readonly RacingLinePoint[] points = new RacingLinePoint[Capacity];

    // The way of each point. The points of a turn belong to the way behind it.
    private readonly MapPlace[] places = new MapPlace[Capacity];
    private int count;

    // Where the next point comes from.
    private MapPlace head;

    /// <param name="map">The streets.</param>
    /// <param name="vehicle">The car that has to follow the line.</param>
    /// <param name="style">How the car uses the streets.</param>
    public RouteLine(RoadMap map, VehicleSettings vehicle, RouteStyle style)
    {
        this.map = map;
        this.vehicle = vehicle;
        this.style = style;
    }

    public ReadOnlySpan<RacingLinePoint> Points => points.AsSpan(0, count);

    /// <summary>Whether the line ends here, because there is no way behind its last junction.</summary>
    public bool HasEnd { get; private set; }

    /// <param name="point">The index of a point.</param>
    /// <returns>The index of the way that the point belongs to.</returns>
    public int GetWay(int point) => places[point].Way;

    /// <param name="point">The index of a point that is not in a turn.</param>
    public MapPlace GetPlace(int point) => places[point];

    /// <param name="point">The index of a point.</param>
    /// <returns>True between two ways.</returns>
    public bool IsInTurn(int point) => places[point].Sample == InTurn;

    /// <summary>Starts a new line.</summary>
    /// <param name="start">The first point.</param>
    /// <param name="chooser">Decides where the line leads.</param>
    public void Start(MapPlace start, IWayChooser chooser)
    {
        // Two points are the least that a line needs.
        var lastStart = GetTurnSample(start.Way) - (int)(2f * PointDistance);
        head = start with { Sample = Math.Clamp(start.Sample, 0, Math.Max(lastStart, 0)) };
        count = 0;
        Grow(chooser, closest: 0);
    }

    /// <summary>Removes points far behind the car and adds new ones at the end when they are needed.</summary>
    /// <param name="closest">The index of the point next to the car.</param>
    /// <param name="chooser">Decides where the line leads.</param>
    /// <returns>How many points were removed at the start.</returns>
    public int Update(int closest, IWayChooser chooser)
    {
        if (HasEnd || points[count - 1].Distance - points[closest].Distance > style.LookAhead)
        {
            return 0;
        }

        var removed = Math.Max(closest - PointsBehind, 0);
        count -= removed;
        Array.Copy(points, removed, points, 0, count);
        Array.Copy(places, removed, places, 0, count);
        Grow(chooser, closest - removed);

        return removed;
    }

    /// <summary>Forgets everything behind the end of the current way and chooses again.</summary>
    /// <param name="closest">The index of the point next to the car.</param>
    /// <param name="chooser">Decides where the line leads.</param>
    public void ChooseAgain(int closest, IWayChooser chooser)
    {
        var way = places[closest].Way;
        var end = closest;

        while (end < count && places[end].Way == way)
        {
            end++;
        }

        // Within a turn, the way behind it may have no points of its own yet.
        if (end == count || places[end - 1].Sample == InTurn)
        {
            return;
        }

        count = end;
        head = places[end - 1] with { Sample = places[end - 1].Sample + (int)PointDistance };
        Grow(chooser, closest);
    }

    private void Grow(IWayChooser chooser, int closest)
    {
        var first = count;
        HasEnd = false;

        while (!HasEnd && (count < 2 ||
                           points[count - 1].Distance - points[closest].Distance < style.LookAhead + GrowthLength))
        {
            if (head.Sample <= GetTurnSample(head.Way))
            {
                AddSample();
            }
            else
            {
                var next = chooser.ChooseNext(head.Way);

                if (next == RoadMap.None)
                {
                    HasEnd = true;
                }
                else
                {
                    AddTurn(next);
                }
            }
        }

        // The distances start at 0 again, otherwise they would lose their precision on a long drive.
        var start = points[0].Distance;

        for (var i = 0; i < count; i++)
        {
            points[i] = points[i] with { Distance = points[i].Distance - start };
        }

        for (var i = Math.Max(first - 1, 0); i < count; i++)
        {
            Bend(i);
        }

        SpeedPlan.Apply(points.AsSpan(0, count), vehicle, style.GripUse);
    }

    /// <returns>The last cross-section of a way before the turn at its end.</returns>
    private int GetTurnSample(int way) => map.Ways[way].SampleCount - 1 - GetCut(way);

    /// <returns>The number of cross-sections at both ends of a way that belong to turns.</returns>
    private int GetCut(int way) => (int)MathF.Min(style.CornerCut, map.Ways[way].SampleCount / 3f);

    private void AddSample()
    {
        var sample = map.Ways[head.Way].GetSample(head.Sample);
        Add(
            sample.Center + sample.Right * style.GetOffset(sample.Width),
            sample.Right,
            sample.Up,
            sample.Width,
            style.GetOffset(sample.Width),
            head);
        head = head with { Sample = head.Sample + (int)PointDistance };
    }

    /// <summary>
    /// Connects two ways with a curve that is close to an arc and as wide as the corner between them allows.
    /// </summary>
    private void AddTurn(int nextWay)
    {
        var way = map.Ways[head.Way];
        var lastSample = way.SampleCount - 1;

        // After another choice, the line may already lead closer to the junction.
        var turnSample = Math.Clamp(head.Sample - (int)PointDistance, GetTurnSample(head.Way), lastSample);
        var cut = GetCut(nextWay);

        while ((turnSample < lastSample || cut > 0) &&
               !FitsCorner(way.GetSample(turnSample), map.Ways[nextWay].GetSample(cut)))
        {
            turnSample = Math.Min(turnSample + (int)PointDistance, lastSample);
            cut = Math.Max(cut - (int)PointDistance, 0);
        }

        while (head.Sample <= turnSample)
        {
            AddSample();
        }

        var from = way.GetSample(turnSample);
        var to = map.Ways[nextWay].GetSample(cut);
        var (fromOffset, toOffset) = (style.GetOffset(from.Width), style.GetOffset(to.Width));
        var start = from.Center + from.Right * fromOffset;
        var chord = to.Center + to.Right * toOffset - start;
        var length = chord.Length();
        var angle = MathF.Acos(Math.Clamp(Vector3.Dot(from.Forward, to.Forward), -1f, 1f));
        var handle = angle < StraightAngle
            ? length / 3f
            : length * 2f / 3f * MathF.Tan(angle / 4f) / MathF.Sin(angle / 2f);
        var (first, second) = (from.Forward * handle, chord - to.Forward * handle);
        var steps = (int)(length / PointDistance);

        for (var i = 1; i <= steps; i++)
        {
            var share = i / (steps + 1f);
            var rest = 1f - share;
            var place = 3f * rest * rest * share * first + 3f * rest * share * share * second +
                        share * share * share * chord;
            var direction = rest * rest * first + 2f * rest * share * (second - first) +
                            share * share * (chord - second);
            var up = Vector3.Normalize(Vector3.Lerp(from.Up, to.Up, share));

            Add(
                start + place,
                Vector3.Normalize(Vector3.Cross(direction, up)),
                up,
                float.Lerp(from.Width, to.Width, share),
                float.Lerp(fromOffset, toOffset, share),
                new MapPlace(nextWay, InTurn));
        }

        head = new MapPlace(nextWay, cut);
    }

    /// <returns>True if the arc between two cross-sections does not lead over the curb at the inside.</returns>
    private bool FitsCorner(in RoadSample from, in RoadSample to)
    {
        var angle = MathF.Acos(Math.Clamp(Vector3.Dot(from.Forward, to.Forward), -1f, 1f));

        if (angle < StraightAngle)
        {
            return true;
        }

        // Both arcs have the same direction in the middle of the corner. Seen from the point where the middles of the
        // roads meet, their distances to it follow from their radii.
        var (sine, cosine) = MathF.SinCos(angle / 2f);
        var radius = (to.Center - from.Center).Length() / (2f * sine);
        var halfWidth = MathF.Min(from.Width, to.Width) / 2f;
        var space = vehicle.BodyWidth / 2f + CurbGap;

        return (radius - JunctionLayout.MinCurbRadius) * (1f - cosine) <= halfWidth - space * cosine;
    }

    private void Add(
        WorldPosition position, Vector3 right, Vector3 up, float width, float offset, MapPlace place)
    {
        var distance = 0f;

        if (count > 0)
        {
            var step = (position - points[count - 1].Position).Length();

            // Points that are too close to each other would show a curve where there is none.
            if (step < MinPointDistance)
            {
                return;
            }

            distance = points[count - 1].Distance + step;
        }

        if (count == Capacity)
        {
            throw new InvalidOperationException($"A route needs more than {Capacity} points.");
        }

        var limit = MathF.Max(width / 2f - vehicle.BodyWidth / 2f, 0f);
        places[count] = place;
        points[count++] = new RacingLinePoint(
            position,
            Forward: Vector3.Cross(up, right),
            right,
            up,
            Curvature: Vector3.Zero,
            distance,
            RoomLeft: MathF.Max(limit + offset, 0f),
            RoomRight: MathF.Max(limit - offset, 0f),
            Speed: 0f,
            Drift: 0);
    }

    /// <summary>Finds the direction and the curvature of a point from its neighbors.</summary>
    private void Bend(int index)
    {
        if (index == 0 || index == count - 1)
        {
            return;
        }

        var before = points[index].Position - points[index - 1].Position;
        var after = points[index + 1].Position - points[index].Position;
        var (beforeLength, afterLength) = (before.Length(), after.Length());

        points[index] = points[index] with
        {
            Forward = Vector3.Normalize(before + after),
            Curvature = (after / afterLength - before / beforeLength) * (2f / (beforeLength + afterLength))
        };
    }
}
