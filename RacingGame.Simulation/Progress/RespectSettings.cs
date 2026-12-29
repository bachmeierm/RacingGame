namespace RacingGame.Simulation.Progress;

/// <summary>What the player gets respect for, and where it becomes safe.</summary>
public sealed record RespectSettings
{
    /// <summary>For an escape, multiplied by the heat level.</summary>
    [ValueRange(0f, 1000f)]
    public required int EscapePerHeatLevel { get; init; }

    [ValueRange(0f, 1000f)]
    public required int Wreck { get; init; }

    [ValueRange(0f, 100f)]
    public required int NearMiss { get; init; }

    /// <summary>For a won race in the city.</summary>
    [ValueRange(0f, 2000f)]
    public required int Race { get; init; }

    /// <summary>How much has to be saved until Mara accepts a duel.</summary>
    [ValueRange(0f, 100000f)]
    public required int MaraUnlock { get; init; }

    /// <summary>The place of the hideout in the world. It moves to the closest street.</summary>
    [ValueRange(-5000f, 5000f, "m")]
    public required float HideoutX { get; init; }

    [ValueRange(-5000f, 5000f, "m")]
    public required float HideoutZ { get; init; }
}
