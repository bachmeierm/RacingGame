namespace RacingGame.Simulation.Crashes;

/// <summary>How the player has wrecked another car.</summary>
public enum TakedownKind
{
    /// <summary>In no special way.</summary>
    Simple,

    /// <summary>Hit in its side.</summary>
    TBone,

    /// <summary>Hit from behind.</summary>
    Rear,

    /// <summary>Pushed along a wall or into it.</summary>
    Grinding,

    /// <summary>Hit by a car of the traffic that the player has pushed.</summary>
    TrafficCheck,

    /// <summary>The player has landed on it.</summary>
    Vertical,

    /// <summary>Buried below the pipes of a pursuit breaker.</summary>
    PursuitBreaker
}
