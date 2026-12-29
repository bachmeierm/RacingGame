namespace RacingGame.Simulation.Police;

/// <summary>What the police wants from the player.</summary>
public enum PursuitState
{
    /// <summary>Nothing, the police is on patrol.</summary>
    None,

    /// <summary>The police knows where the player is.</summary>
    Chase,

    /// <summary>The police has lost sight and looks around where it saw the player last.</summary>
    Search
}
