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

    private readonly WorldPosition origin;
    private readonly MapLine[] lines;

    /// <param name="streets">The streets of the city.</param>
    /// <param name="canyon">The road whose end is the first junction of the city.</param>
    public MapImage(StreetNetwork streets, Road canyon)
    {
        origin = streets.Origin;
        lines =
        [
            CreateLine([.. GetPoints(canyon), Vector2.Zero], canyon.Samples[0].Width),
            .. streets.Streets.ToArray().Select(street => CreateLine(
                [
                    GetJunction(streets, street.Line.Start),
                    .. GetPoints(street.Road),
                    GetJunction(streets, street.Line.End)
                ],
                street.Line.Width))
        ];
    }

    public ReadOnlySpan<MapLine> Lines => lines;

    public Vector2 GetPoint(WorldPosition position)
    {
        var offset = position - origin;
        return new Vector2(offset.X, offset.Z);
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

    private static MapLine CreateLine(Vector2[] points, float width)
    {
        var kept = new List<Vector2> { points[0] };
        Simplify(points, kept);
        var min = kept.Aggregate(Vector2.Min);
        var max = kept.Aggregate(Vector2.Max);

        return new MapLine([.. kept], width, (min + max) / 2f, Vector2.Distance(min, max) / 2f);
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
}
