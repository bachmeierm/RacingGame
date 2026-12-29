using RacingGame.Simulation;

namespace RacingGame.Effects;

/// <summary>The flames that come out of the exhaust pipes.</summary>
internal sealed record ExhaustSettings
{
    /// <summary>The length of the flames while the boost is active.</summary>
    [ValueRange(0f, 3f, "m")]
    public required float BoostFlameLength { get; init; }

    /// <summary>The length of the flames at the beginning of a backfire.</summary>
    [ValueRange(0f, 3f, "m")]
    public required float BackfireLength { get; init; }

    [ValueRange(0f, 30f)]
    public required float FlameBrightness { get; init; }

    /// <summary>How bright flames light the road and the smoke behind the car.</summary>
    [ValueRange(0f, 10f)]
    public required float LightBrightness { get; init; }

    /// <summary>The chance of a backfire when the engine shifts up or the driver lifts the throttle.</summary>
    [ValueRange(0f, 1f)]
    public required float BackfireChance { get; init; }

    /// <summary>Lifting the throttle below this share of the redline causes no backfire.</summary>
    [ValueRange(0f, 1f)]
    public required float BackfireMinEngineSpeed { get; init; }

    /// <summary>The sparks of a single backfire.</summary>
    [ValueRange(0f, 50f)]
    public required float SparksPerBackfire { get; init; }
}
