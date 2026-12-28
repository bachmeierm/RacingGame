namespace RacingGame.Simulation.Races;

/// <summary>What decided a duel.</summary>
public enum DuelDecision
{
    /// <summary>Whether points were left at the end.</summary>
    Points,

    /// <summary>The chaser passed the leader and stayed ahead.</summary>
    Passed,

    /// <summary>One of the cars fell off the road.</summary>
    Fell,

    /// <summary>The chaser was too far behind for too long.</summary>
    LeftBehind
}
