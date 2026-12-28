namespace RacingGame.RHI;

/// <summary>Identifies a storage buffer. Shaders access it by its <see cref="Index"/>. The default value is never valid.</summary>
public readonly record struct BufferHandle(uint Index, uint Generation);
