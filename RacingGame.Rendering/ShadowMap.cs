using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="ToMap">Transforms positions relative to the camera to the clip space of the map.</param>
/// <param name="Texture">The index of the depth texture.</param>
/// <param name="TexelsPerSide">The size of the texture.</param>
/// <param name="TexelSize">
/// The size of a texel in meters. For a lamp it grows with the distance, and this is its size in 1 m.
/// </param>
/// <remarks>Must match View.hlsli.</remarks>
internal readonly record struct ShadowMap(Matrix4x4 ToMap, uint Texture, float TexelsPerSide, float TexelSize);
