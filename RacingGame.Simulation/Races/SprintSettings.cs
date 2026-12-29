namespace RacingGame.Simulation.Races;

/// <summary>The rules of a sprint and how the opponent drives in it.</summary>
public sealed record SprintSettings
{
    [ValueRange(1f, 10f, "s")]
    public required float CountdownTime { get; init; }

    /// <summary>The share of the grip that the opponent uses.</summary>
    [ValueRange(0.3f, 1f)]
    public required float GripUse { get; init; }

    [ValueRange(60f, 300f, "km/h")]
    public required float MaxSpeedKmh { get; init; }

    /// <summary>
    /// The share of the speed that an opponent far ahead gives away, so that the player can catch up.
    /// </summary>
    [ValueRange(0f, 0.6f)]
    public required float RubberBand { get; init; }
}
