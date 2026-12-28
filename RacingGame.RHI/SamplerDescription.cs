namespace RacingGame.RHI;

public readonly record struct SamplerDescription(TextureFilter Filter, TextureAddressMode AddressMode);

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
