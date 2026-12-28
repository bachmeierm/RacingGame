namespace RacingGame.Simulation.Races;

public enum DuelPhase
{
    /// <summary>Both cars wait at the start.</summary>
    Countdown,
    Racing,

    /// <summary>The first round is over, and the second one waits for the player.</summary>
    Intermission,
    Finished
}
