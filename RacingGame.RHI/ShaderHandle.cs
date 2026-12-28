namespace RacingGame.RHI;

/// <summary>Identifies a compiled shader. The default value is never valid.</summary>
public readonly record struct ShaderHandle(uint Index, uint Generation);
