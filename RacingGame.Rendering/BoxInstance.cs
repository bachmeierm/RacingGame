using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Position">The center relative to the camera.</param>
/// <param name="Rotation">The rotation from box space to world space.</param>
/// <param name="HalfSize">Half of the edge lengths.</param>
/// <param name="Color">The linear RGB color.</param>
/// <param name="StripeColor">The color of diagonal stripes on the sides, one per length of the box along Z.</param>
/// <param name="Emission">The light that the box itself gives off, in linear RGB.</param>
/// <remarks>Must match Box.hlsl.</remarks>
public readonly record struct BoxInstance(
    Vector3 Position,
    Quaternion Rotation,
    Vector3 HalfSize,
    Vector3 Color,
    Vector3 StripeColor,
    Vector3 Emission = default)
{
    /// <summary>Creates a box with a single color.</summary>
    public BoxInstance(
        Vector3 position,
        Quaternion rotation,
        Vector3 halfSize,
        Vector3 color,
        Vector3 emission = default)
        : this(position, rotation, halfSize, color, color, emission)
    {
    }
}
