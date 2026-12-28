using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>What all draws of the scene share.</summary>
/// <remarks>Must match View.hlsli.</remarks>
internal readonly record struct ViewConstants(
    Matrix4x4 ViewProjection,
    Vector3 GroundPosition,
    Vector3 MoonDirection,
    Vector3 MoonColor,
    Vector3 SkyColor,
    uint LightBuffer,
    uint FirstLight,
    uint LightCount);
