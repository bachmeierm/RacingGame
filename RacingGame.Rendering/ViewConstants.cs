using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>What all passes of the scene share. Shadow maps only need the transformation.</summary>
/// <param name="ViewProjection">Transforms positions relative to the camera to clip space.</param>
/// <param name="Right">From the middle of the picture to its right edge, in a distance of 1 m.</param>
/// <param name="Up">From the middle of the picture to its upper edge, in a distance of 1 m.</param>
/// <param name="Forward">The direction in which the camera looks.</param>
/// <param name="PixelSize">The size of a pixel, where 1 is the whole picture.</param>
/// <param name="GroundPosition">See <see cref="CameraView.GroundPosition"/>.</param>
/// <param name="MoonDirection">The normalized direction to the moon.</param>
/// <param name="MoonColor">The light of the moon.</param>
/// <param name="SkyColor">The light from everywhere else.</param>
/// <param name="LightBuffer">The buffer with <see cref="SpotLight"/>.</param>
/// <param name="FirstLight">The first element in the buffer.</param>
/// <param name="LightCount">The number of lamps that move.</param>
/// <param name="ShadowBuffer">The buffer with <see cref="ShadowMap"/>.</param>
/// <param name="FirstShadow">The first element in the buffer.</param>
/// <param name="ShadowSampler">The sampler that compares depth.</param>
/// <param name="Fog">The look of the fog.</param>
/// <param name="FogRange">The distance that the grid of the fog covers.</param>
/// <param name="FogPatternPosition">The position of the camera among the clouds of the fog.</param>
/// <param name="FogVolume">The result of the <see cref="FogRenderer"/>.</param>
/// <param name="FogSampler">The sampler for the volume.</param>
/// <param name="CityPosition">The middle of the city, relative to the camera.</param>
/// <param name="CityBrightness">The brightness of the city, 0 if there is none.</param>
/// <param name="Lamps">The lamps that never move.</param>
/// <param name="MirrorProjection">Transforms positions to the picture of the mirrored scene.</param>
/// <param name="MirrorTexture">What puddles reflect.</param>
/// <param name="BlurredMirrorTexture">What damp asphalt reflects.</param>
/// <param name="HasMirror">1 if these textures are up to date.</param>
/// <param name="IsMirror">1 if this is the view of the mirrored scene itself.</param>
/// <remarks>Must match View.hlsli.</remarks>
internal readonly record struct ViewConstants(
    Matrix4x4 ViewProjection,
    Vector3 Right,
    Vector3 Up,
    Vector3 Forward,
    Vector2 PixelSize,
    Vector3 GroundPosition,
    Vector3 MoonDirection,
    Vector3 MoonColor,
    Vector3 SkyColor,
    uint LightBuffer,
    uint FirstLight,
    uint LightCount,
    uint ShadowBuffer,
    uint FirstShadow,
    uint ShadowSampler,
    Fog Fog,
    float FogRange,
    Vector3 FogPatternPosition,
    uint FogVolume,
    uint FogSampler,
    Vector3 CityPosition,
    float CityBrightness,
    LampConstants Lamps,
    Matrix4x4 MirrorProjection,
    uint MirrorTexture,
    uint BlurredMirrorTexture,
    uint HasMirror,
    uint IsMirror);
