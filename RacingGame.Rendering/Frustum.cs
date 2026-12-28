using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>The four side planes of a view. Nothing is too close or too far away.</summary>
internal readonly struct Frustum
{
    private readonly Vector4 left;
    private readonly Vector4 right;
    private readonly Vector4 bottom;
    private readonly Vector4 top;

    /// <param name="viewProjection">Transforms positions relative to the camera to clip space.</param>
    public Frustum(in Matrix4x4 viewProjection)
    {
        var x = new Vector4(viewProjection.M11, viewProjection.M21, viewProjection.M31, viewProjection.M41);
        var y = new Vector4(viewProjection.M12, viewProjection.M22, viewProjection.M32, viewProjection.M42);
        var w = new Vector4(viewProjection.M14, viewProjection.M24, viewProjection.M34, viewProjection.M44);

        left = Normalize(w + x);
        right = Normalize(w - x);
        bottom = Normalize(w + y);
        top = Normalize(w - y);
    }

    /// <returns>False if the sphere is certainly not visible.</returns>
    public bool CanSee(Vector3 center, float radius)
    {
        var position = new Vector4(center, 1f);

        return Vector4.Dot(left, position) >= -radius &&
               Vector4.Dot(right, position) >= -radius &&
               Vector4.Dot(bottom, position) >= -radius &&
               Vector4.Dot(top, position) >= -radius;
    }

    private static Vector4 Normalize(Vector4 plane) => plane / new Vector3(plane.X, plane.Y, plane.Z).Length();
}
