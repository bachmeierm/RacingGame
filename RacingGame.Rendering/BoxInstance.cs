using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A box or another shape that is stretched to fill it.</summary>
/// <param name="Position">The center relative to the camera.</param>
/// <param name="Rotation">The rotation from box space to world space.</param>
/// <param name="HalfSize">Half of the edge lengths.</param>
/// <param name="Color">The linear RGB color.</param>
/// <param name="StripeColor">The color of diagonal stripes on the sides, one per length of the box along Z.</param>
/// <param name="Emission">The light that the box itself gives off, in linear RGB.</param>
/// <param name="Reflection">
/// How strongly the box sends light back to the lamp, like the foil of a road sign. 0 for ordinary surfaces.
/// </param>
/// <remarks>Must match Box.hlsl.</remarks>
public readonly record struct BoxInstance(
    Vector3 Position,
    Quaternion Rotation,
    Vector3 HalfSize,
    Vector3 Color,
    Vector3 StripeColor,
    Vector3 Emission,
    float Reflection)
{
    /// <summary>Creates a box with a single color that gives off no light and reflects evenly.</summary>
    /// <remarks>
    /// Has no optional color. The compiler would silently mix it up with the stripes of the other constructor.
    /// </remarks>
    public BoxInstance(Vector3 position, Quaternion rotation, Vector3 halfSize, Vector3 color)
        : this(position, rotation, halfSize, color, color, Emission: Vector3.Zero, Reflection: 0f)
    {
    }
}
