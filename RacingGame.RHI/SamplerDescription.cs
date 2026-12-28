namespace RacingGame.RHI;

public readonly record struct SamplerDescription(TextureFilter Filter, TextureAddressMode AddressMode)
{
    /// <summary>
    /// Compares depth instead of returning it: 1 where the given depth is at least as great as the stored one, which
    /// means closer. Shaders have to declare it as a comparison sampler.
    /// </summary>
    public bool ComparesDepth { get; init; }
}

public enum TextureFilter
{
    Nearest,
    Linear
}

public enum TextureAddressMode
{
    Repeat,
    ClampToEdge
}
