namespace RacingGame.RHI;

/// <summary>Identifies a texture. Shaders access it by its <see cref="Index"/>. The default value is never valid.</summary>
public readonly record struct TextureHandle(uint Index, uint Generation);
