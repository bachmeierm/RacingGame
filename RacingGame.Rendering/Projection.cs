using System.Numerics;

namespace RacingGame.Rendering;

internal static class Projection
{
    private const float NearPlane = 0.1f;

    /// <summary>
    /// Creates a right-handed perspective without a far plane. Depth is reversed: 1 at the near plane and 0 at infinity,
    /// which keeps the precision of floating point depth nearly constant over the whole distance.
    /// </summary>
    public static Matrix4x4 CreatePerspective(float verticalFieldOfView, float aspectRatio)
    {
        var scale = 1f / MathF.Tan(verticalFieldOfView / 2f);

        return new Matrix4x4(
            scale / aspectRatio, 0f, 0f, 0f,
            0f, scale, 0f, 0f,
            0f, 0f, 0f, -1f,
            0f, 0f, NearPlane, 0f);
    }
}
