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

    /// <returns>How often the size of the window is halved for the sharpest part of the glow.</returns>
    public static int GetFirstBloomLevel(this GraphicsQuality quality) => quality == GraphicsQuality.Low ? 2 : 1;
}
