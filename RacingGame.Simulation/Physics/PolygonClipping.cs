using System.Numerics;

namespace RacingGame.Simulation.Physics;

internal static class PolygonClipping
{
    /// <summary>Keeps the part of a convex polygon with dot(point, normal) &lt;= limit.</summary>
    /// <param name="polygon">The corners in order.</param>
    /// <param name="normal">The normal of the plane, pointing to the part that is cut off.</param>
    /// <param name="limit">The position of the plane along its normal.</param>
    /// <param name="output">Receives the corners. Needs room for one more than the polygon has.</param>
    /// <returns>The number of corners written to the output.</returns>
    public static int Clip(ReadOnlySpan<Vector3> polygon, Vector3 normal, float limit, Span<Vector3> output)
    {
        var count = 0;

        for (var i = 0; i < polygon.Length; i++)
        {
            var current = polygon[i];
            var next = polygon[(i + 1) % polygon.Length];
            var currentDistance = Vector3.Dot(current, normal) - limit;
            var nextDistance = Vector3.Dot(next, normal) - limit;

            if (currentDistance <= 0f)
            {
                output[count++] = current;
            }

            if (currentDistance <= 0f != nextDistance <= 0f)
            {
                output[count++] = Vector3.Lerp(current, next, currentDistance / (currentDistance - nextDistance));
            }
        }

        return count;
    }
}
