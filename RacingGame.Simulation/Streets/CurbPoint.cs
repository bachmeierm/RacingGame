using System.Numerics;

namespace RacingGame.Simulation.Streets;

/// <summary>A point at the edge of the lanes, from which the curb and the sidewalk lead away.</summary>
/// <param name="Position">The edge of the lanes relative to the origin of the network.</param>
/// <param name="Outwards">The level and normalized direction away from the lanes.</param>
/// <param name="SidewalkWidth">The width of the sidewalk in meters.</param>
public readonly record struct CurbPoint(Vector3 Position, Vector3 Outwards, float SidewalkWidth)
{
    /// <summary>
    /// The corners of the cross-section: edge of the lanes, top of the curb, outer edge of the sidewalk and its foot
    /// inside of the ground.
    /// </summary>
    public const int CornerCount = 4;

    /// <summary>The corner at the outer edge of the sidewalk.</summary>
    public const int OuterCorner = 2;

    public const float CurbHeight = 0.12f;

    // Slanted, so that bodies that slide along do not get caught.
    private const float CurbWidth = 0.08f;
    private const float FootWidth = 0.8f;
    private const float FootDepth = 0.5f;

    /// <param name="index">Less than <see cref="CornerCount"/>.</param>
    public Vector3 GetCorner(int index) => index switch
    {
        0 => Position,
        1 => GetPoint(CurbWidth, CurbHeight),
        2 => GetPoint(CurbWidth + SidewalkWidth, CurbHeight),
        3 => GetPoint(CurbWidth + SidewalkWidth + FootWidth, -FootDepth),
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    private Vector3 GetPoint(float distance, float height) =>
        Position + Outwards * distance + new Vector3(0f, height, 0f);
}
