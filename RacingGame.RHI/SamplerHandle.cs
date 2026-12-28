namespace RacingGame.RHI;

/// <summary>Identifies a sampler. Shaders access it by its <see cref="Index"/>. The default value is never valid.</summary>
public readonly record struct SamplerHandle(uint Index, uint Generation);
