using RacingGame.Audio;
using RacingGame.Simulation;

namespace RacingGame.Sound;

/// <summary>How loud everything is and how the engines sound.</summary>
internal sealed record SoundSettings
{
    /// <summary>The loudness of everything.</summary>
    [ValueRange(0f, 1f)]
    public required float Volume { get; init; }

    [ValueRange(0f, 1f)]
    public required float EngineVolume { get; init; }

    /// <summary>Longer pipes sound deeper.</summary>
    [ValueRange(0.5f, 6f, "m")]
    public required float ExhaustLength { get; init; }

    /// <summary>The share of noise in every combustion.</summary>
    [ValueRange(0f, 1f)]
    public required float EngineRoughness { get; init; }

    /// <summary>How much the combustions differ from each other.</summary>
    [ValueRange(0f, 1f)]
    public required float EngineUnevenness { get; init; }

    /// <summary>The beat of the V8, caused by one row of cylinders that is quieter than the other.</summary>
    [ValueRange(0f, 1f)]
    public required float EngineRumble { get; init; }

    /// <summary>The highest frequency without throttle.</summary>
    [ValueRange(200f, 8000f, "Hz")]
    public required float CoastingCutoff { get; init; }

    /// <summary>The highest frequency with full throttle.</summary>
    [ValueRange(200f, 12000f, "Hz")]
    public required float FullLoadCutoff { get; init; }

    public EngineTone GetEngineTone() => new(
        ExhaustLength, EngineRoughness, EngineUnevenness, EngineRumble, CoastingCutoff, FullLoadCutoff);
}
