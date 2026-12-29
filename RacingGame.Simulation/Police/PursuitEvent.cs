namespace RacingGame.Simulation.Police;

/// <summary>What changed in a pursuit within one step.</summary>
public enum PursuitEvent
{
    None,
    Started,
    Caught,
    Escaped
}
