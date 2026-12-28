using RacingGame.Simulation;

namespace RacingGame.Effects;

/// <summary>The look of the torches at start and finish.</summary>
internal sealed record TorchSettings
{
    /// <summary>The sparks of a single torch.</summary>
    [ValueRange(0f, 400f, "/s")]
    public required float SparksPerSecond { get; init; }

    /// <summary>How fast sparks leave the torch, which defines its height.</summary>
    [ValueRange(1f, 15f, "m/s")]
    public required float SparkSpeed { get; init; }

    /// <summary>The largest angle between a spark and the middle of the fountain.</summary>
    [ValueRange(0f, 45f, "°")]
    public required float SpreadDegrees { get; init; }

    [ValueRange(0f, 20f, "/s")]
    public required float SmokePerSecond { get; init; }

    [ValueRange(0f, 20f)]
    public required float LightBrightness { get; init; }

    [ValueRange(5f, 100f, "m")]
    public required float LightRange { get; init; }

    /// <summary>How long the torches burn stronger after the start or the finish of a round.</summary>
    [ValueRange(0f, 10f, "s")]
    public required float SurgeDuration { get; init; }

    /// <summary>Multiplies number and speed of the sparks and the light at the beginning of the surge.</summary>
    [ValueRange(1f, 2f)]
    public required float SurgeFactor { get; init; }
}
