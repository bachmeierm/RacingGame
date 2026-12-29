namespace RacingGame.Simulation.Progress;

/// <summary>What the player gets respect and money for, and where both become safe.</summary>
public sealed record ProgressSettings
{
    /// <summary>The respect for an escape, multiplied by the heat level.</summary>
    [ValueRange(0f, 1000f)]
    public required int EscapePerHeatLevel { get; init; }

    /// <summary>The respect for a wrecked police car.</summary>
    [ValueRange(0f, 1000f)]
    public required int Wreck { get; init; }

    /// <summary>The respect for passing a car closely.</summary>
    [ValueRange(0f, 100f)]
    public required int NearMiss { get; init; }

    /// <summary>The respect for a won race in the city. Its money is part of the race.</summary>
    [ValueRange(0f, 2000f)]
    public required int Race { get; init; }

    /// <summary>Everything else brings this much money for each point of respect.</summary>
    [ValueRange(0f, 20f, "$")]
    public required float MoneyPerRespect { get; init; }

    /// <summary>The share of the prize that respect can add to it.</summary>
    [ValueRange(0f, 3f)]
    public required float MaxRespectBonus { get; init; }

    /// <summary>The saved respect that brings the whole bonus.</summary>
    [ValueRange(100f, 100000f)]
    public required int FullBonusRespect { get; init; }

    /// <summary>The share of the prize for winning a race again.</summary>
    [ValueRange(0f, 1f)]
    public required float RepeatedPrizeShare { get; init; }

    /// <summary>How many zones have to belong to the player until Mara accepts a duel.</summary>
    [ValueRange(0f, 7f)]
    public required int MaraUnlockZones { get; init; }

    /// <summary>The place of the hideout in the world. It moves to the closest street.</summary>
    [ValueRange(-5000f, 5000f, "m")]
    public required float HideoutX { get; init; }

    [ValueRange(-5000f, 5000f, "m")]
    public required float HideoutZ { get; init; }
}
