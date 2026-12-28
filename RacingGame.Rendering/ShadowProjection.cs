using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>Finds out which part of the world each shadow map covers.</summary>
internal static class ShadowProjection
{
    /// <summary>The number of maps for the moon, each for a larger surrounding of the camera.</summary>
    public const int MoonMapCount = 4;

    // Things this far away in the direction of the moon still throw shadows.
    private const float CasterDistance = 1500f;

    // The distance from the camera up to which each map is used, in meters.
    private static readonly float[] MoonMapDistances = [18f, 70f, 300f, 1400f];

    /// <param name="camera">The point of view.</param>
    /// <param name="aspectRatio">The width of the picture divided by its height.</param>
    /// <param name="moonDirection">The normalized direction to the moon.</param>
    /// <param name="map">From 0 for the closest surrounding to <see cref="MoonMapCount"/> - 1.</param>
    /// <param name="texelsPerSide">The size of the map.</param>
    /// <param name="texelSize">The size of a texel in meters.</param>
    /// <returns>
    /// The transformation from positions relative to the camera to the clip space of the map. Depth is reversed.
    /// </returns>
    public static Matrix4x4 CreateForMoon(
        in CameraView camera,
        float aspectRatio,
        Vector3 moonDirection,
        int map,
        int texelsPerSide,
        out float texelSize)
    {
        var near = map == 0 ? 0f : MoonMapDistances[map - 1];
        var (distance, radius) = GetSphere(camera.VerticalFieldOfView, aspectRatio, near, MoonMapDistances[map]);
        var center = Vector3.Transform(new Vector3(0f, 0f, -distance), camera.Orientation);
        var (right, up) = GetAxes(moonDirection);

        texelSize = 2f * radius / texelsPerSide;

        // The map moves in whole texels through the world, otherwise the edges of all shadows would crawl.
        var x = SnapToTexel(camera.GetDistanceAlong(right), Vector3.Dot(center, right), texelSize);
        var y = SnapToTexel(camera.GetDistanceAlong(up), Vector3.Dot(center, up), texelSize);
        var z = Vector3.Dot(center, moonDirection);

        // Depth is 1 at the farthest object that can throw a shadow and 0 behind the visible part.
        var depthScale = 1f / (CasterDistance + 2f * radius);
        var depthOffset = (radius - z) * depthScale;

        return new Matrix4x4(
            right.X / radius, up.X / radius, moonDirection.X * depthScale, 0f,
            right.Y / radius, up.Y / radius, moonDirection.Y * depthScale, 0f,
            right.Z / radius, up.Z / radius, moonDirection.Z * depthScale, 0f,
            -x / radius, -y / radius, depthOffset, 1f);
    }

    /// <param name="light">The lamp.</param>
    /// <param name="texelsPerSide">The size of the map.</param>
    /// <param name="texelSize">The size of a texel in a distance of 1 m.</param>
    /// <inheritdoc cref="CreateForMoon" path="/returns"/>
    public static Matrix4x4 CreateForLight(in SpotLight light, int texelsPerSide, out float texelSize)
    {
        var angle = 2f * MathF.Acos(light.OuterCosine);
        var (right, up) = GetAxes(-light.Direction);
        texelSize = 2f * MathF.Tan(angle / 2f) / texelsPerSide;

        var back = -light.Direction;
        var view = new Matrix4x4(
            right.X, up.X, back.X, 0f,
            right.Y, up.Y, back.Y, 0f,
            right.Z, up.Z, back.Z, 0f,
            -Vector3.Dot(light.Position, right),
            -Vector3.Dot(light.Position, up),
            -Vector3.Dot(light.Position, back),
            1f);

        return view * Projection.CreatePerspective(angle, aspectRatio: 1f);
    }

    /// <summary>
    /// Finds a sphere around a slice of the view. Its size does not change while the camera turns, so neither does the
    /// sharpness of the shadows.
    /// </summary>
    private static (float Distance, float Radius) GetSphere(
        float verticalFieldOfView,
        float aspectRatio,
        float near,
        float far)
    {
        // The distance of the corners from the axis of the view, in 1 m.
        var corner = MathF.Tan(verticalFieldOfView / 2f) * MathF.Sqrt(1f + aspectRatio * aspectRatio);
        var distance = MathF.Min(far, (near + far) / 2f * (1f + corner * corner));
        var radius = new Vector2(far - distance, far * corner).Length();

        // Whole numbers hide rounding errors, which would change the size of the texels.
        return (distance, MathF.Ceiling(radius));
    }

    /// <returns>Two axes that form a right-handed system with the direction that points to the light.</returns>
    private static (Vector3 Right, Vector3 Up) GetAxes(Vector3 toLight)
    {
        var reference = MathF.Abs(toLight.Y) < 0.99f ? Vector3.UnitY : Vector3.UnitZ;
        var right = Vector3.Normalize(Vector3.Cross(reference, toLight));

        return (right, Vector3.Cross(toLight, right));
    }

    /// <param name="origin">The position of the camera along an axis.</param>
    /// <param name="offset">The position relative to the camera.</param>
    /// <param name="texelSize">The size of a texel in meters.</param>
    /// <returns>The position relative to the camera, moved to the closest texel in the world.</returns>
    private static float SnapToTexel(double origin, float offset, float texelSize) =>
        (float)(Math.Round((origin + offset) / texelSize) * texelSize - origin);
}
