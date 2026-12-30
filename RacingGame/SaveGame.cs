using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>What the player keeps after the game was closed. Older files do not contain everything.</summary>
internal sealed record SaveGame
{
    /// <summary>The respect that was saved in the hideout.</summary>
    public required int Respect { get; init; }

    /// <summary>The money that was saved in the hideout.</summary>
    public int Money { get; init; }

    /// <summary>The names of all races that the player has won.</summary>
    public string[] WonRaces { get; init; } = [];

    /// <summary>The stages of all parts in the car that are not stock.</summary>
    public Dictionary<TuningPart, int> Parts { get; init; } = [];

    /// <summary>How the car looks, or null for the one from the factory.</summary>
    public CarStyle? Style { get; init; }

    /// <summary>All parts for the look that the player owns.</summary>
    public Dictionary<StylePart, int[]> StyleParts { get; init; } = [];

    /// <summary>Whether the quarter belongs to the player.</summary>
    public bool HasBeatenMara { get; init; }
}
