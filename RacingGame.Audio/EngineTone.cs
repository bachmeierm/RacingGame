namespace RacingGame.Audio;

/// <summary>How an engine sounds.</summary>
/// <param name="ExhaustLength">The length of the pipes in meters. Longer ones sound deeper.</param>
/// <param name="Roughness">The share of noise in every combustion.</param>
/// <param name="Unevenness">How much the combustions differ from each other, from 0 to 1.</param>
/// <param name="Rumble">How much quieter one row of cylinders is, from 0 to 1. Causes the beat of a V8.</param>
/// <param name="CoastingCutoff">The highest frequency in Hz without throttle.</param>
/// <param name="FullLoadCutoff">The highest frequency in Hz with full throttle.</param>
public sealed record EngineTone(
    float ExhaustLength,
    float Roughness,
    float Unevenness,
    float Rumble,
    float CoastingCutoff,
    float FullLoadCutoff);
