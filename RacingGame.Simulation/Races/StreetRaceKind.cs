namespace RacingGame.Simulation.Races;

public enum StreetRaceKind
{
    /// <summary>From one place to another. The first at the finish wins.</summary>
    Sprint,

    /// <summary>Several laps. The first at the finish wins.</summary>
    Circuit,

    /// <summary>Alone against the clock. Every gate gives more time.</summary>
    Checkpoint,

    /// <summary>Alone. Enough points for drifting have to be collected before the time is over.</summary>
    Drift
}
