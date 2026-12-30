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

    [ValueRange(0f, 1f)]
    public required float TireVolume { get; init; }

    [ValueRange(0f, 1f)]
    public required float WindVolume { get; init; }

    /// <summary>The loudness of the boost and of backfires.</summary>
    [ValueRange(0f, 1f)]
    public required float ExhaustVolume { get; init; }

    /// <summary>The loudness of crashes and scraping.</summary>
    [ValueRange(0f, 1f)]
    public required float ImpactVolume { get; init; }

    /// <summary>The loudness of the strongest turbo.</summary>
    [ValueRange(0f, 1f)]
    public required float TurboVolume { get; init; }

    /// <summary>The loudness of the camera, the tools and the gate.</summary>
    [ValueRange(0f, 1f)]
    public required float WorkshopVolume { get; init; }

    /// <summary>The loudness of the tones while Mara arrives.</summary>
    [ValueRange(0f, 1f)]
    public required float EntranceVolume { get; init; }

    /// <summary>Longer pipes sound deeper.</summary>
    [ValueRange(0.5f, 6f, "m")]
    public required float ExhaustLength { get; init; }

    /// <summary>Another length keeps both engines apart.</summary>
    [ValueRange(0.5f, 6f, "m")]
    public required float OpponentExhaustLength { get; init; }

    /// <summary>The engines of the traffic, compared to those of the racers.</summary>
    [ValueRange(0f, 1f)]
    public required float TrafficVolume { get; init; }

    [ValueRange(0.5f, 6f, "m")]
    public required float TrafficExhaustLength { get; init; }

    [ValueRange(0f, 1f)]
    public required float SirenVolume { get; init; }

    [ValueRange(0f, 1f)]
    public required float RadioVolume { get; init; }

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

    public EngineTone GetOpponentTone() => GetPlayerTone() with { ExhaustLength = OpponentExhaustLength };

    /// <summary>Quiet cars without the beat of a V8.</summary>
    public EngineTone GetTrafficTone() => GetPlayerTone() with { ExhaustLength = TrafficExhaustLength, Rumble = 0f };

    public EngineTone GetPlayerTone() => new(
        ExhaustLength, EngineRoughness, EngineUnevenness, EngineRumble, CoastingCutoff, FullLoadCutoff);
}
