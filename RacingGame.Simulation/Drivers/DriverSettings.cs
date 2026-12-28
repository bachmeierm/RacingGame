namespace RacingGame.Simulation.Drivers;

/// <summary>The values that define how a computer-controlled driver drives.</summary>
public sealed record DriverSettings
{
    /// <summary>The share of the grip and the brakes that the driver plans with. More is faster and riskier.</summary>
    [ValueRange(0.3f, 1f)]
    public required float GripUse { get; init; }

    /// <summary>The driver drifts through tight curves that turn at least this far.</summary>
    [ValueRange(45f, 360f, "°")]
    public required float DriftTurnDegrees { get; init; }

    /// <summary>The distance between the side of the car on the racing line and the edge of the lanes.</summary>
    [ValueRange(0f, 3f, "m")]
    public required float EdgeDistance { get; init; }

    /// <summary>How much the driver blocks a rival behind and pushes one ahead. 0 ignores the rival.</summary>
    [ValueRange(0f, 1f)]
    public required float Aggression { get; init; }

    /// <summary>How often the driver brakes too late while a rival is close behind.</summary>
    [ValueRange(0f, 10f, "/min")]
    public required float MistakesPerMinute { get; init; }

    /// <summary>
    /// The share of engine power that the driver gains far behind the rival and loses far ahead. 0 turns it off.
    /// </summary>
    [ValueRange(0f, 0.5f)]
    public required float RubberBand { get; init; }
}
