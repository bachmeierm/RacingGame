namespace RacingGame.Cars;

/// <summary>A smooth line through given heights or widths along the length of a car.</summary>
/// <param name="points">Where the line passes, from the front (-Z) to the back.</param>
internal sealed class Curve(params (float Z, float Value)[] points)
{
    public float Start => points[0].Z;

    public float End => points[^1].Z;

    /// <summary>The highest value of all points.</summary>
    public float Maximum { get; } = points.Max(point => point.Value);

    /// <returns>The value at a place, or that of the closest end outside of the points.</returns>
    public float Get(float z)
    {
        if (z <= points[0].Z)
        {
            return points[0].Value;
        }

        for (var i = 1; i < points.Length; i++)
        {
            if (z <= points[i].Z)
            {
                var (start, end) = (points[i - 1], points[i]);
                var length = end.Z - start.Z;
                var share = (z - start.Z) / length;
                var startTangent = GetSlope(i - 1) * length;
                var endTangent = GetSlope(i) * length;

                // A cubic Hermite curve.
                var squared = share * share;
                var cubed = squared * share;

                return (2f * cubed - 3f * squared + 1f) * start.Value + (cubed - 2f * squared + share) * startTangent +
                       (3f * squared - 2f * cubed) * end.Value + (cubed - squared) * endTangent;
            }
        }

        return points[^1].Value;
    }

    /// <returns>The slope in a point, limited so that the line never swings beyond its points.</returns>
    private float GetSlope(int index)
    {
        if (index == 0 || index == points.Length - 1)
        {
            return 0f;
        }

        var before = GetSlopeBetween(index - 1, index);
        var after = GetSlopeBetween(index, index + 1);

        return before * after <= 0f ? 0f : 2f * before * after / (before + after);
    }

    private float GetSlopeBetween(int first, int second) =>
        (points[second].Value - points[first].Value) / (points[second].Z - points[first].Z);
}
