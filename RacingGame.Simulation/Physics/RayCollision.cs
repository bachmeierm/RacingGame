using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>Finds where a ray enters a surface. Rays that start inside of an object do not hit it.</summary>
internal static class RayCollision
{
    // Lets neighboring triangles overlap a little, so that no ray slips through between them.
    private const float TriangleTolerance = 1e-5f;

    /// <param name="triangle">The triangle relative to the origin of the ray.</param>
    /// <param name="direction">The normalized direction.</param>
    /// <param name="hit">The hit on the front of the triangle, at any distance.</param>
    public static bool TryHitTriangle(in Triangle triangle, Vector3 direction, out RayHit hit)
    {
        hit = default;

        var approach = -Vector3.Dot(direction, triangle.Normal);
        var height = -Vector3.Dot(triangle.A, triangle.Normal);

        if (approach <= 0f || height < 0f)
        {
            return false;
        }

        // The volumes between the ray and each edge have the same sign if the ray passes inside of all three.
        var ab = Vector3.Dot(direction, Vector3.Cross(triangle.B, triangle.A));
        var bc = Vector3.Dot(direction, Vector3.Cross(triangle.C, triangle.B));
        var ca = Vector3.Dot(direction, Vector3.Cross(triangle.A, triangle.C));
        var minimum = -TriangleTolerance * (ab + bc + ca);

        if (ab < minimum || bc < minimum || ca < minimum)
        {
            return false;
        }

        hit = new RayHit(height / approach, triangle.Normal, triangle.IsLoose);
        return true;
    }

    /// <param name="height">The height of the origin above the ground.</param>
    /// <param name="direction">The normalized direction.</param>
    /// <param name="hit">The hit on the ground, at any distance.</param>
    public static bool TryHitGround(float height, Vector3 direction, out RayHit hit)
    {
        if (height < 0f || direction.Y >= 0f)
        {
            hit = default;
            return false;
        }

        hit = new RayHit(height / -direction.Y, Vector3.UnitY);
        return true;
    }

    /// <param name="origin">The origin of the ray relative to the center of the box.</param>
    /// <param name="direction">The normalized direction.</param>
    /// <param name="orientation">The orientation of the box.</param>
    /// <param name="halfSize">Half of the edge lengths of the box.</param>
    /// <param name="hit">The hit on the box, at any distance.</param>
    public static bool TryHitBox(
        Vector3 origin,
        Vector3 direction,
        Quaternion orientation,
        Vector3 halfSize,
        out RayHit hit)
    {
        hit = default;

        var toLocal = Quaternion.Conjugate(orientation);
        var localOrigin = Vector3.Transform(origin, toLocal);
        var localDirection = Vector3.Transform(direction, toLocal);

        // The ray is inside the box where it is between the two faces of all three axes.
        var enter = 0f;
        var exit = float.PositiveInfinity;
        var enterAxis = -1;

        for (var i = 0; i < 3; i++)
        {
            if (localDirection[i] == 0f)
            {
                if (MathF.Abs(localOrigin[i]) > halfSize[i])
                {
                    return false;
                }

                continue;
            }

            var center = -localOrigin[i] / localDirection[i];
            var extent = MathF.Abs(halfSize[i] / localDirection[i]);

            if (center - extent > enter)
            {
                enter = center - extent;
                enterAxis = i;
            }

            exit = MathF.Min(exit, center + extent);
        }

        if (enterAxis < 0 || enter > exit)
        {
            return false;
        }

        var normal = Vector3.Zero;
        normal[enterAxis] = -MathF.Sign(localDirection[enterAxis]);
        hit = new RayHit(enter, Vector3.Transform(normal, orientation));

        return true;
    }
}
