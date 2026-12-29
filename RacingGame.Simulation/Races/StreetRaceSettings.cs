namespace RacingGame.Simulation.Races;

/// <summary>What all races in the city have in common.</summary>
public sealed record StreetRaceSettings
{
    /// <summary>The level of the best opponents.</summary>
    public const int MaxLevel = 3;

    /// <summary>How long the camera shows each car before the countdown.</summary>
    [ValueRange(0.5f, 4f, "s")]
    public required float IntroTimePerCar { get; init; }

    [ValueRange(1f, 10f, "s")]
    public required float CountdownTime { get; init; }

    /// <summary>The share of the grip that an opponent of the first level uses.</summary>
    [ValueRange(0.3f, 1f)]
    public required float GripUse { get; init; }

    /// <summary>How much more each further level uses.</summary>
    [ValueRange(0f, 0.2f)]
    public required float GripUsePerLevel { get; init; }

    [ValueRange(60f, 300f, "km/h")]
    public required float MaxSpeedKmh { get; init; }

    [ValueRange(0f, 60f, "km/h")]
    public required float MaxSpeedPerLevelKmh { get; init; }

    /// <summary>
    /// The share of the speed that an opponent far ahead gives away, so that the player can catch up.
    /// </summary>
    [ValueRange(0f, 0.6f)]
    public required float RubberBand { get; init; }

    /// <summary>Slower drifts bring no points.</summary>
    [ValueRange(10f, 100f, "km/h")]
    public required float DriftMinSpeedKmh { get; init; }

    /// <summary>Smaller angles bring no points.</summary>
    [ValueRange(5f, 40f, "°")]
    public required float DriftMinAngleDegrees { get; init; }

    /// <summary>The points per second for a drift with 45° at 100 km/h.</summary>
    [ValueRange(50f, 2000f)]
    public required float DriftPoints { get; init; }

    /// <summary>After this time in a drift, its points count twice, then three times and so on.</summary>
    [ValueRange(0.5f, 10f, "s")]
    public required float DriftMultiplierTime { get; init; }

    [ValueRange(1f, 10f)]
    public required int DriftMaxMultiplier { get; init; }

    /// <summary>Two drifts with less time between them belong to the same series.</summary>
    [ValueRange(0.2f, 4f, "s")]
    public required float DriftPauseTime { get; init; }

    /// <param name="level">From 1 to <see cref="MaxLevel"/>.</param>
    public float GetGripUse(int level) => MathF.Min(GripUse + GripUsePerLevel * (level - 1), 1f);

    /// <param name="level">From 1 to <see cref="MaxLevel"/>.</param>
    /// <returns>In m/s.</returns>
    public float GetMaxSpeed(int level) => (MaxSpeedKmh + MaxSpeedPerLevelKmh * (level - 1)) / 3.6f;
}
