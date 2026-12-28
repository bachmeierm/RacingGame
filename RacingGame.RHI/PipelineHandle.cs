namespace RacingGame.RHI;

/// <summary>Identifies a graphics or compute pipeline. The default value is never valid.</summary>
public readonly record struct PipelineHandle(uint Index, uint Generation);
