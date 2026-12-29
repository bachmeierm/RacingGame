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
    /// <summary>Matches <see cref="Building.Taper"/>.</summary>
    public float Taper { get; init; }

    /// <summary>Matches <see cref="Building.Clearance"/>.</summary>
    public float Clearance { get; init; }

    public Vector2 Side => new(Front.Y, -Front.X);

    // The normal of the right side in the directions of Side and Front.
    private Vector2 SideNormal => Vector2.Normalize(new Vector2(2f * HalfDepth, -Taper));

    public Vector2 GetCorner(int index)
    {
        var halfWidth = index < 2 ? HalfWidth - Taper : HalfWidth;

        return Center + Side * (index is 0 or 3 ? -halfWidth : halfWidth) +
               Front * (index < 2 ? -HalfDepth : HalfDepth);
    }

    /// <param name="point">Any point.</param>
    /// <param name="margin">Enlarges the plan at every side.</param>
    public bool Contains(Vector2 point, float margin)
    {
        var offset = point - Center;
        var ahead = Vector2.Dot(offset, Front);

        // Both sides are the same, so the right one is enough.
        return MathF.Abs(ahead) < HalfDepth + margin &&
               GetSideDistance(MathF.Abs(Vector2.Dot(offset, Side)), ahead) < margin;
    }

    /// <returns>True if less than a distance is between both plans.</returns>
    public bool IsCloserThan(in Lot other, float distance) =>
        !IsSeparated(this, other, distance) && !IsSeparated(other, this, distance);

    /// <returns>True if one of the sides of the first plan has all corners of the second one behind it.</returns>
    private static bool IsSeparated(in Lot first, in Lot second, float distance)
    {
        var (front, back) = (float.PositiveInfinity, float.PositiveInfinity);
        var (right, left) = (float.PositiveInfinity, float.PositiveInfinity);

        for (var i = 0; i < 4; i++)
        {
            var offset = second.GetCorner(i) - first.Center;
            var (along, ahead) = (Vector2.Dot(offset, first.Side), Vector2.Dot(offset, first.Front));
            front = MathF.Min(front, ahead - first.HalfDepth);
            back = MathF.Min(back, -ahead - first.HalfDepth);
            right = MathF.Min(right, first.GetSideDistance(along, ahead));
            left = MathF.Min(left, first.GetSideDistance(-along, ahead));
        }

        return MathF.Max(MathF.Max(front, back), MathF.Max(right, left)) >= distance;
    }

    /// <returns>How far a place is beyond the right side, negative on the inner side.</returns>
    private float GetSideDistance(float along, float ahead) =>
        Vector2.Dot(new Vector2(along - HalfWidth, ahead - HalfDepth), SideNormal);
}
