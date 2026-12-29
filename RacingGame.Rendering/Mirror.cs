using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>What a camera sees in a wet street, which acts like a horizontal mirror.</summary>
internal static class Mirror
{
    // Closer to the ground, the reflection would consist of a few stretched pixels.
    private const float MinHeight = 0.2f;

    /// <returns>False if the camera is not above the ground.</returns>
    public static bool IsVisible(in Plane ground) => ground.D > MinHeight;

    /// <summary>
    /// Transforms positions relative to the camera to the clip space of the reflection. Everything below the ground is
    /// cut off. The picture is flipped sideways, so that triangles keep their direction.
    /// </summary>
    /// <param name="viewProjection">The transformation of the camera.</param>
    /// <param name="maxSlope">
    /// The largest distance from the camera to a visible place that is 1 m in front of it.
    /// </param>
    /// <param name="ground">The surface relative to the camera.</param>
    public static Matrix4x4 CreateProjection(in Matrix4x4 viewProjection, float maxSlope, in Plane ground)
    {
        var result = Matrix4x4.CreateReflection(ground) * viewProjection * Matrix4x4.CreateScale(-1f, 1f, 1f);

        // The depth is 1 at the ground and falls along every ray, but never below 0. So the ground replaces the near
        // plane.
        var scale = 1f / maxSlope;
        result.M13 = result.M14 - scale * ground.Normal.X;
        result.M23 = result.M24 - scale * ground.Normal.Y;
        result.M33 = result.M34 - scale * ground.Normal.Z;
        result.M43 = result.M44 - scale * ground.D;

        return result;
    }
}
