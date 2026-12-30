namespace RacingGame.Simulation.Progress;

/// <summary>Whether the player can buy the next stage of a part.</summary>
public enum TuningOffer
{
    /// <summary>There is no further stage.</summary>
    Complete,

    /// <summary>A race has to be won first.</summary>
    Locked,

    /// <summary>The player has not saved enough money.</summary>
    TooExpensive,

    Available
}
