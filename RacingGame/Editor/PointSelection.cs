namespace RacingGame.Editor;

/// <summary>A part of the road from one control point to another.</summary>
/// <param name="First">The index of the first point.</param>
/// <param name="Count">The number of points, 0 if nothing is selected.</param>
internal readonly record struct PointSelection(int First, int Count)
{
    public bool IsEmpty => Count == 0;

    public int Last => First + Count - 1;

    public bool Contains(int index) => index >= First && index <= Last;

    /// <returns>The smallest part that contains the old one and another point.</returns>
    public PointSelection ExtendTo(int index)
    {
        if (IsEmpty)
        {
            return new PointSelection(index, 1);
        }

        var first = Math.Min(First, index);
        return new PointSelection(first, Math.Max(Last, index) - first + 1);
    }

    /// <returns>The part that still exists if the road has fewer points.</returns>
    public PointSelection Limit(int pointCount) =>
        First >= pointCount ? default : this with { Count = Math.Min(Count, pointCount - First) };
}
