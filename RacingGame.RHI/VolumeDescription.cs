namespace RacingGame.RHI;

/// <summary>Describes a texture with three dimensions.</summary>
public readonly record struct VolumeDescription(uint Width, uint Height, uint Depth, PixelFormat Format);
