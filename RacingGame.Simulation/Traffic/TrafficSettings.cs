namespace RacingGame.Simulation.Traffic;

/// <summary>How the civilians drive.</summary>
public sealed record TrafficSettings
{
    /// <summary>The most cars at the same time.</summary>
    [ValueRange(0f, 40f)]
    public required int CarCount { get; init; }

    [ValueRange(20f, 120f, "km/h")]
    public required float SpeedKmh { get; init; }

    /// <summary>The share of the grip that the drivers use in curves and for braking.</summary>
    [ValueRange(0.1f, 0.8f)]
    public required float GripUse { get; init; }

    /// <summary>New cars appear at least this far away from the player, always out of sight.</summary>
    [ValueRange(60f, 400f, "m")]
    public required float MinDistance { get; init; }

    /// <summary>Cars that are further away from the player are used again somewhere else.</summary>
    [ValueRange(150f, 1000f, "m")]
    public required float MaxDistance { get; init; }

    /// <summary>An impact that changes the speed of a car by this much stops its driver for a while.</summary>
    [ValueRange(1f, 30f, "km/h")]
    public required float CrashSpeedKmh { get; init; }

    /// <summary>How long the driver needs to drive on after a crash.</summary>
    [ValueRange(1f, 30f, "s")]
    public required float ShockTime { get; init; }
}
