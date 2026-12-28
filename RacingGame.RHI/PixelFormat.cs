namespace RacingGame.RHI;

public enum PixelFormat
{
    Rgba8Srgb,
    Bgra8Srgb,

    /// <summary>Linear colors that may be brighter than 1.</summary>
    Rgba16Float,
    Depth32Float
}
