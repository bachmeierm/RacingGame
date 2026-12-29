using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>The four side planes of a view and, if there is a limit, the far one. Nothing is too close.</summary>
internal readonly struct Frustum
{
    private readonly Vector4 left;
    private readonly Vector4 right;
    private readonly Vector4 bottom;
    private readonly Vector4 top;
    private readonly Vector4 far;

    /// <param name="viewProjection">Transforms positions relative to the camera to clip space.</param>
    public Frustum(in Matrix4x4 viewProjection)
        : this(viewProjection, far: Vector4.UnitW)
    {
    }

    /// <param name="viewProjection">Transforms positions relative to the camera to clip space.</param>
    /// <param name="light">The lamp whose view this is. It does not see anything beyond its range.</param>
    public Frustum(in Matrix4x4 viewProjection, in SpotLight light)
        : this(
            viewProjection,
            new Vector4(-light.Direction, Vector3.Dot(light.Direction, light.Position) + light.Range))
    {
    }

    private Frustum(in Matrix4x4 viewProjection, Vector4 far)
    {
        this.far = far;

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
               Vector4.Dot(top, position) >= -radius &&
               Vector4.Dot(far, position) >= -radius;
    }

    private static Vector4 Normalize(Vector4 plane) => plane / new Vector3(plane.X, plane.Y, plane.Z).Length();
}
