using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>The cross-section of a guardrail beam: a thin sheet with two ridges towards the road.</summary>
public static class RailBeamShape
{
    private static readonly Vector2[] Corners =
    [
        new(-0.6f, 1f), new(1f, 0.7f), new(1f, 0.4f), new(-0.6f, 0.1f),
        new(-0.6f, -0.1f), new(1f, -0.4f), new(1f, -0.7f), new(-0.6f, -1f),
        new(-1f, -1f), new(0.6f, -0.7f), new(0.6f, -0.4f), new(-1f, -0.1f),
        new(-1f, 0.1f), new(0.6f, 0.4f), new(0.6f, 0.7f), new(-1f, 1f)
    ];

    /// <summary>
    /// The closed outline, first the front from top to bottom and then the back in the opposite direction. X points
    /// towards the road, Y up, and both go from -1 to 1. Opposite corners of the sheet have indices with the same sum.
    /// </summary>
    public static ReadOnlySpan<Vector2> Outline => Corners;
}
