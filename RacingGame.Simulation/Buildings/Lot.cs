using System.Numerics;

namespace RacingGame.Simulation.Buildings;

/// <summary>The ground plan of a building, seen from above with X to the right and Z down.</summary>
internal readonly record struct Lot(
    BuildingKind Kind,
    Vector2 Center,
    Vector2 Front,
    float HalfWidth,
    float HalfDepth,
    float Height,
    uint Seed)
{
    public Vector2 Side => new(Front.Y, -Front.X);

    public Vector2 GetCorner(int index) => Center +
        Side * (index is 0 or 3 ? -HalfWidth : HalfWidth) + Front * (index < 2 ? -HalfDepth : HalfDepth);

    /// <param name="point">Any point.</param>
    /// <param name="margin">Enlarges the plan at every side.</param>
    public bool Contains(Vector2 point, float margin)
    {
        var offset = point - Center;
        return MathF.Abs(Vector2.Dot(offset, Side)) < HalfWidth + margin &&
               MathF.Abs(Vector2.Dot(offset, Front)) < HalfDepth + margin;
    }

    /// <returns>True if less than a distance is between both plans.</returns>
    public bool IsCloserThan(in Lot other, float distance) =>
        !IsSeparated(this, other, distance) && !IsSeparated(other, this, distance);

    /// <returns>True if one of the sides of the first plan has all corners of the second one behind it.</returns>
    private static bool IsSeparated(in Lot first, in Lot second, float distance)
    {
        foreach (var (axis, halfSize) in
                 (ReadOnlySpan<(Vector2, float)>)[(first.Side, first.HalfWidth), (first.Front, first.HalfDepth)])
        {
            var center = Vector2.Dot(second.Center - first.Center, axis);
            var reach = MathF.Abs(Vector2.Dot(second.Side, axis)) * second.HalfWidth +
                        MathF.Abs(Vector2.Dot(second.Front, axis)) * second.HalfDepth;

            if (MathF.Abs(center) >= halfSize + reach + distance)
            {
                return true;
            }
        }

        return false;
    }
}
