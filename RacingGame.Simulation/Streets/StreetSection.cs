using System.Numerics;

namespace RacingGame.Simulation.Streets;

/// <summary>A cross-section of a street. Between two of them, the street is straight.</summary>
/// <param name="Left">The left edge of the lanes when looking from the start to the end of the street.</param>
/// <param name="Right">The right edge of the lanes.</param>
/// <param name="Distance">The distance from the first cross-section along the street in meters.</param>
public readonly record struct StreetSection(CurbPoint Left, CurbPoint Right, float Distance)
{
    /// <param name="across">From -1 at the left edge of the lanes to 1 at the right one.</param>
    public Vector3 GetPoint(float across) => Vector3.Lerp(Left.Position, Right.Position, (across + 1f) / 2f);
}
