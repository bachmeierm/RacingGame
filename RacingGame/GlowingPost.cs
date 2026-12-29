using System.Numerics;
using RacingGame.Rendering;

namespace RacingGame;

/// <summary>Posts and beams of light that mark places. They are no obstacles.</summary>
internal static class GlowingPost
{
    private const float Width = 0.08f;
    private const float Height = 0.9f;

    // Beams are visible from afar and start above the cars.
    private const float BeamWidth = 0.25f;
    private const float BeamHeight = 40f;
    private const float BeamStart = 5f;

    /// <param name="ground">The place on the ground relative to the camera.</param>
    /// <param name="orientation">The direction.</param>
    /// <param name="glow">The light in linear RGB.</param>
    public static BoxInstance Create(Vector3 ground, Quaternion orientation, Vector3 glow) =>
        Create(ground + Vector3.UnitY * (Height / 2f), Width, Height, orientation, glow);

    /// <inheritdoc cref="Create(Vector3, Quaternion, Vector3)"/>
    public static BoxInstance CreateBeam(Vector3 ground, Quaternion orientation, Vector3 glow) =>
        Create(ground + Vector3.UnitY * (BeamStart + BeamHeight / 2f), BeamWidth, BeamHeight, orientation, glow);

    private static BoxInstance Create(
        Vector3 center, float width, float height, Quaternion orientation, Vector3 glow)
    {
        var color = glow * 0.03f;

        return new BoxInstance(
            center, orientation, new Vector3(width / 2f, height / 2f, width / 2f), color, color, glow, Reflection: 0f);
    }
}
