using System.Numerics;

namespace RacingGame.Simulation.Buildings;

/// <summary>A line around an area, seen from above with X to the right and Z down. The area is on its left.</summary>
internal sealed class ClosedLine
{
    private const float PointDistance = 1f;

    // Half of the distance over which a direction is measured.
    private const float DirectionReach = 0.75f;

    private readonly Vector2[] points;
    private readonly float[] distances;

    public ClosedLine(Vector2[] points)
    {
        this.points = points;
        distances = new float[points.Length + 1];

        for (var i = 0; i < points.Length; i++)
        {
            distances[i + 1] = distances[i] + Vector2.Distance(points[i], points[(i + 1) % points.Length]);
        }
    }

    public ReadOnlySpan<Vector2> Points => points;

    public float Length => distances[^1];

    /// <returns>The direction out of the area at a line in the given direction.</returns>
    public static Vector2 GetFront(Vector2 along) => new(-along.Y, along.X);

    /// <param name="distance">The distance along the line, which may go around it more than once.</param>
    public Vector2 GetPoint(float distance)
    {
        distance = (distance % Length + Length) % Length;
        var index = Array.BinarySearch(distances, distance);
        index = Math.Min(index < 0 ? ~index - 1 : index, points.Length - 1);
        var share = (distance - distances[index]) / MathF.Max(distances[index + 1] - distances[index], 1e-6f);

        return Vector2.Lerp(points[index], points[(index + 1) % points.Length], share);
    }

    /// <param name="distance">The distance along the line.</param>
    public Vector2 GetDirection(float distance) =>
        Vector2.Normalize(GetPoint(distance + DirectionReach) - GetPoint(distance - DirectionReach));

    /// <summary>Creates a line inside of this one with the same distance to it everywhere.</summary>
    /// <returns>The line, or null if the area is too narrow.</returns>
    public ClosedLine? CreateInset(float inset)
    {
        var result = new List<Vector2>();
        var count = (int)MathF.Ceiling(Length / PointDistance);

        for (var i = 0; i < count; i++)
        {
            var distance = Length * i / count;
            var point = GetPoint(distance) - GetFront(GetDirection(distance)) * inset;

            // At a corner, the moved points overtake each other.
            if (Contains(point) && !Array.Exists(
                    points, other => Vector2.Distance(other, point) < inset - PointDistance / 4f))
            {
                result.Add(point);
            }
        }

        return result.Count < 3 ? null : new ClosedLine([.. result]);
    }

    public bool Contains(Vector2 point)
    {
        var isInside = false;

        for (var (i, last) = (0, points.Length - 1); i < points.Length; last = i++)
        {
            var (a, b) = (points[i], points[last]);

            if (a.Y > point.Y != b.Y > point.Y && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
            {
                isInside = !isInside;
            }
        }

        return isInside;
    }

    /// <returns>The direction of the longest straight piece.</returns>
    public Vector2 GetLongestDirection()
    {
        var longest = Enumerable.Range(0, points.Length).MaxBy(i => distances[i + 1] - distances[i]);
        return Vector2.Normalize(points[(longest + 1) % points.Length] - points[longest]);
    }
}
