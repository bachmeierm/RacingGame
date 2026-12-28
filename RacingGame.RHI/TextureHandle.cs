namespace RacingGame.RHI;

/// <summary>Identifies a texture of a <see cref="GraphicsDevice"/>. The default value is never valid.</summary>
public readonly record struct TextureHandle(uint Index, uint Generation);
