using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Trades the quality of the picture for speed.</summary>
public enum GraphicsQuality
{
    Low,
    Medium,
    High,
    Ultra
}

internal static class GraphicsQualityExtensions
{
    public static SampleCount GetSampleCount(this GraphicsQuality quality) => quality switch
    {
        GraphicsQuality.Low => SampleCount.One,
        GraphicsQuality.Medium => SampleCount.Two,
        GraphicsQuality.High => SampleCount.Four,
        GraphicsQuality.Ultra => SampleCount.Eight,
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, message: null)
    };

    /// <returns>The width and height of every shadow map in texels.</returns>
    public static int GetShadowMapSize(this GraphicsQuality quality) => quality switch
    {
        GraphicsQuality.Low or GraphicsQuality.Medium => 1024,
        GraphicsQuality.High => 2048,
        GraphicsQuality.Ultra => 4096,
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, message: null)
    };

    /// <returns>The number of cells for the fog.</returns>
    public static FogGrid GetFogGrid(this GraphicsQuality quality) => quality switch
    {
        GraphicsQuality.Low => new FogGrid(96, 56, 48),
        GraphicsQuality.Medium => new FogGrid(128, 72, 64),
        GraphicsQuality.High => new FogGrid(160, 88, 96),
        GraphicsQuality.Ultra => new FogGrid(240, 136, 128),
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, message: null)
    };

    /// <returns>How often the size of the window is halved for reflections in wet streets.</returns>
    public static int GetMirrorLevel(this GraphicsQuality quality) => quality switch
    {
        GraphicsQuality.Low or GraphicsQuality.Medium => 2,
        GraphicsQuality.High => 1,
        GraphicsQuality.Ultra => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, message: null)
    };

    /// <returns>How often the size of the window is halved for the sharpest part of the glow.</returns>
    public static int GetFirstBloomLevel(this GraphicsQuality quality) => quality == GraphicsQuality.Low ? 2 : 1;
}
