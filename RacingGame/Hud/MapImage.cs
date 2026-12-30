using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;

namespace RacingGame.Hud;

/// <summary>
/// The streets as lines for all maps. Places are in meters with north at the top, so Y grows to the south.
/// </summary>
internal sealed class MapImage
{
    // How far a line may be away from the real street in meters.
    private const float Tolerance = 0.8f;

    // A long road shows its name several times, about once in this distance in meters.
    private const float LabelDistance = 700f;

    // Shortcuts are dashed. A dash and the gap behind it have these lengths in meters.
    private const float DashLength = 16f;
    private const float GapLength = 13f;

    private static readonly BlockStyle[] Styles = Enum.GetValues<BlockStyle>();

    private readonly WorldPosition origin;
    private readonly MapLine[] lines;
    private readonly MapZone[] zones;
    private readonly MapLabel[] labels;
    private readonly MapLandmark[] landmarks;

    /// <param name="streets">The streets of the city.</param>
    /// <param name="canyon">The road whose end is the first junction of the city.</param>
    /// <param name="canyonName">The name of that road.</param>
    public MapImage(StreetNetwork streets, Road canyon, string canyonName)
    {
        origin = streets.Origin;
        var courses = streets.Streets.ToArray().Select(street => new Course(
            street.Line.Name,
            [
                GetJunction(streets, street.Line.Start),
                .. GetPoints(street.Road),
                GetJunction(streets, street.Line.End)
            ],
            [RoadStructure.None, .. GetStructures(street.Road)],
            street.Line.Width,
            street.Line.IsShortcut)).Prepend(new Course(
            canyonName,
            [.. GetPoints(canyon), Vector2.Zero],
            GetStructures(canyon),
            canyon.Samples[0].Width,
            IsShortcut: false)).ToArray();
        lines =
        [
            .. courses.SelectMany(course =>
                course.IsShortcut ? CreateLevels(course).SelectMany(CreateDashes) : CreateLevels(course))
        ];
        zones = [.. Styles.Where(style => streets.Blocks.ToArray().Any(block => block.Style == style))
            .Select(style => CreateZone(streets, style))];
        labels =
        [
            .. courses.SelectMany(course => CreateLabels(Simplify(course.Points), course.Name))
                .OrderByDescending(label => label.Length)
        ];
        landmarks =
        [
            .. streets.Landmarks.ToArray().Select(landmark => new MapLandmark(
                LandmarkNames.Get(landmark.Kind), GetPoint(new WorldPosition(landmark.X, 0, landmark.Z))))
        ];
        Min = lines.SelectMany(line => line.Points).Aggregate(Vector2.Min);
        Max = lines.SelectMany(line => line.Points).Aggregate(Vector2.Max);
    }

    public ReadOnlySpan<MapLine> Lines => lines;

    public ReadOnlySpan<MapZone> Zones => zones;

    /// <summary>The names of the streets, the longest streets first.</summary>
    public ReadOnlySpan<MapLabel> Labels => labels;

    public ReadOnlySpan<MapLandmark> Landmarks => landmarks;

    /// <summary>The corner in the north-west.</summary>
    public Vector2 Min { get; }

    /// <summary>The corner in the south-east.</summary>
    public Vector2 Max { get; }

    public Vector2 GetPoint(WorldPosition position)
    {
        var offset = position - origin;
        return new Vector2(offset.X, offset.Z);
    }

    public WorldPosition GetPosition(Vector2 point) => origin + new Vector3(point.X, 0f, point.Y);

    private static MapZone CreateZone(StreetNetwork streets, BlockStyle style)
    {
        var blocks = streets.Blocks.ToArray().Where(block => block.Style == style).ToArray();
        var points = blocks.Select(block => block.GetInnerPoint())
            .Select(point => new Vector2(point.X, point.Z)).ToArray();
        var average = points.Aggregate(Vector2.Add) / points.Length;

        // The average itself can be outside of an angled zone.
        var center = points.MinBy(point => Vector2.Distance(point, average));

        return new MapZone(
            style, ZoneNames.Get(style), center, [.. blocks.Select(block => CreateOutline(block.Outline))]);
    }

    private static Vector2[] CreateOutline(Vector3[] outline)
    {
        var points = outline.Select(point => new Vector2(point.X, point.Z)).ToArray();
        var kept = new List<Vector2> { points[0] };
        Simplify([.. points, points[0]], kept);
        kept.RemoveAt(kept.Count - 1);

        // ImGui fills areas that run clockwise, which have a positive size because Y grows downwards.
        var area = 0f;

        for (var i = 0; i < kept.Count; i++)
        {
            var (a, b) = (kept[i], kept[(i + 1) % kept.Count]);
            area += a.X * b.Y - a.Y * b.X;
        }

        if (area < 0f)
        {
            kept.Reverse();
        }

        return [.. kept];
    }

    private static IEnumerable<MapLabel> CreateLabels(Vector2[] points, string name)
    {
        var length = GetLength(points);
        var count = Math.Max((int)MathF.Round(length / LabelDistance), 1);

        for (var i = 0; i < count; i++)
        {
            var (position, direction) = GetPointAt(points, length * (i + 0.5f) / count);
            yield return new MapLabel(name, position, direction.X < 0f ? -direction : direction, length / count);
        }
    }

    /// <summary>Splits a street where a bridge or a tunnel begins or ends.</summary>
    private static IEnumerable<MapLine> CreateLevels(Course course)
    {
        var last = course.Points.Length - 1;

        for (var start = 0; start < last;)
        {
            var end = start + 1;

            while (end < last && course.Structures[end] == course.Structures[start])
            {
                end++;
            }

            yield return CreateLine(course.Points[start..(end + 1)], course.Width, course.Structures[start]);
            start = end;
        }
    }

    private static IEnumerable<MapLine> CreateDashes(MapLine line)
    {
        var length = GetLength(line.Points);
        var count = Math.Max((int)MathF.Round((length + GapLength) / (DashLength + GapLength)), 1);
        var step = (length + GapLength) / count;

        for (var i = 0; i < count; i++)
        {
            var from = GetPointAt(line.Points, i * step).Position;
            var to = GetPointAt(line.Points, i * step + DashLength).Position;
            yield return CreateLine([from, to], line.Width, line.Structure);
        }
    }

    private static float GetLength(Vector2[] points)
    {
        var length = 0f;

        for (var i = 1; i < points.Length; i++)
        {
            length += Vector2.Distance(points[i - 1], points[i]);
        }

        return length;
    }

    private static (Vector2 Position, Vector2 Direction) GetPointAt(Vector2[] points, float distance)
    {
        for (var i = 1; ; i++)
        {
            var line = points[i] - points[i - 1];
            var length = line.Length();

            if (distance <= length || i == points.Length - 1)
            {
                return (points[i - 1] + line * (distance / length), line / length);
            }

            distance -= length;
        }
    }

    private static Vector2 GetJunction(StreetNetwork streets, int index)
    {
        var center = streets.Junctions[index].Center;
        return new Vector2(center.X, center.Z);
    }

    private Vector2[] GetPoints(Road road)
    {
        var result = new Vector2[road.Samples.Length];

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = GetPoint(road.Samples[i].Center);
        }

        return result;
    }

    private static RoadStructure[] GetStructures(Road road) =>
        [.. road.Samples.ToArray().Select(sample => sample.Structure)];

    private static MapLine CreateLine(Vector2[] points, float width, RoadStructure structure)
    {
        var kept = Simplify(points);
        var min = kept.Aggregate(Vector2.Min);
        var max = kept.Aggregate(Vector2.Max);

        return new MapLine(kept, width, structure, (min + max) / 2f, Vector2.Distance(min, max) / 2f);
    }

    /// <returns>Only the points that the shape needs.</returns>
    private static Vector2[] Simplify(Vector2[] points)
    {
        var kept = new List<Vector2> { points[0] };
        Simplify(points, kept);

        return [.. kept];
    }

    /// <summary>
    /// Adds the points after the first one that the shape needs, always the one furthest from a line.
    /// </summary>
    private static void Simplify(ReadOnlySpan<Vector2> points, List<Vector2> kept)
    {
        var line = points[^1] - points[0];
        var length = MathF.Max(line.Length(), 0.001f);
        var furthest = 0;
        var distance = Tolerance;

        for (var i = 1; i < points.Length - 1; i++)
        {
            var offset = points[i] - points[0];
            var along = Math.Clamp(Vector2.Dot(offset, line) / (length * length), 0f, 1f);
            var toLine = Vector2.Distance(offset, line * along);

            if (toLine > distance)
            {
                (furthest, distance) = (i, toLine);
            }
        }

        if (furthest == 0)
        {
            kept.Add(points[^1]);
            return;
        }

        Simplify(points[..(furthest + 1)], kept);
        Simplify(points[furthest..], kept);
    }

    /// <summary>A whole street with all of its points.</summary>
    /// <param name="Name">What the sign says.</param>
    /// <param name="Points">Its course in meters.</param>
    /// <param name="Structures">What carries it from each point to the next one.</param>
    /// <param name="Width">Its width in meters.</param>
    /// <param name="IsShortcut">Whether it is dashed.</param>
    private sealed record Course(
        string Name, Vector2[] Points, RoadStructure[] Structures, float Width, bool IsShortcut);
}
