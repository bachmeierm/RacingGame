using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A soft spot that always faces the camera.</summary>
/// <param name="Position">The center relative to the camera.</param>
/// <param name="Radius">Half of the width in meters.</param>
/// <param name="Stretch">The direction and length of a streak, or zero for a round spot.</param>
/// <param name="Color">The linear RGB color and the opacity in the middle.</param>
/// <param name="Ground">
/// The normal of the ground and the height of the camera above it. The spot dissolves towards the ground instead of
/// being cut off by it. Zero if there is no ground nearby.
/// </param>
/// <param name="IsLit">1 if it reflects the light around it, 0 if its color already is the light it gives off.</param>
/// <remarks>Must match Particle.hlsl.</remarks>
public readonly record struct ParticleInstance(
    Vector3 Position,
    float Radius,
    Vector3 Stretch,
    Vector4 Color,
    Vector4 Ground,
    uint IsLit);
