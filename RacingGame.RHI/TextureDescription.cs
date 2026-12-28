namespace RacingGame.RHI;

public readonly record struct TextureDescription(uint Width, uint Height, PixelFormat Format)
{
    /// <summary>Only a render target may have more than one. Shaders cannot sample it then.</summary>
    public SampleCount SampleCount { get; init; }
}
