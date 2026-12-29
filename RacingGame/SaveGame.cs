namespace RacingGame;

/// <summary>What the player keeps after the game was closed.</summary>
internal sealed record SaveGame
{
    /// <summary>The respect that was saved in the hideout.</summary>
    public required int Respect { get; init; }

    /// <summary>Whether the quarter belongs to the player. Older files do not contain it.</summary>
    public bool HasBeatenMara { get; init; }
}
