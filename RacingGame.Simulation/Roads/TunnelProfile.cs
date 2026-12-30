using System.Numerics;

namespace RacingGame.Simulation.Roads;

/// <summary>
/// The cross-section of a tunnel. Its ends are wide and high, because they hold back the slope that the road is cut
/// into.
/// </summary>
internal static class TunnelProfile
{
    /// <summary>The room above the road in meters.</summary>
    public const float Height = 5.6f;

    public const float WallThickness = 0.8f;

    private const float CeilingThickness = 0.6f;
    private const float BuriedHeight = 0.6f;

    // The edges of the ceiling lie inside of the walls, because solid shapes must not share edges.
    private const float CeilingOverlap = 0.05f;

    // The first cross-sections at each end form the portal.
    private const int PortalSamples = 4;
    private const float PortalWidth = 15f;
    private const float PortalHeight = 11f;

    // Where a guardrail leads into the tunnel, the wall begins a little behind it. A flush edge would catch cars.
    private const float WallBend = 0.05f;

    /// <param name="inside">The distance from the center line to the wall.</param>
    /// <param name="isLeft">The side of the wall.</param>
    /// <param name="distanceToEnd">See <see cref="RoadBody.GetDistanceToEnd"/>.</param>
    /// <param name="outline">Receives four corners, clockwise when looking along the road.</param>
    public static void GetWall(float inside, bool isLeft, int distanceToEnd, Span<Vector2> outline)
    {
        var isPortal = distanceToEnd < PortalSamples;
        var near = inside + WallBend * Math.Max(0, -distanceToEnd);
        var far = inside + (isPortal ? PortalWidth : WallThickness);
        var (left, right) = isLeft ? (-far, -near) : (near, far);
        WriteBox(left, right, -BuriedHeight, GetTop(isPortal), outline);
    }

    /// <param name="left">The distance from the center line to the left wall.</param>
    /// <param name="right">The distance to the right one.</param>
    /// <param name="distanceToEnd">See <see cref="RoadBody.GetDistanceToEnd"/>.</param>
    /// <param name="outline">Receives four corners, clockwise when looking along the road.</param>
    public static void GetCeiling(float left, float right, int distanceToEnd, Span<Vector2> outline) =>
        WriteBox(
            -left - CeilingOverlap,
            right + CeilingOverlap,
            Height,
            GetTop(distanceToEnd < PortalSamples) - CeilingOverlap,
            outline);

    private static float GetTop(bool isPortal) => isPortal ? PortalHeight : Height + CeilingThickness;

    private static void WriteBox(float left, float right, float bottom, float top, Span<Vector2> outline)
    {
        outline[0] = new Vector2(left, top);
        outline[1] = new Vector2(right, top);
        outline[2] = new Vector2(right, bottom);
        outline[3] = new Vector2(left, bottom);
    }
}
