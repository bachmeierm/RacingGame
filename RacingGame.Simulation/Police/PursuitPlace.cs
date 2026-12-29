namespace RacingGame.Simulation.Police;

/// <summary>Where a car drives in a pursuit, so that several of them do not block each other.</summary>
internal enum PursuitPlace
{
    /// <summary>Right behind the player.</summary>
    Behind,

    /// <summary>Next to the left side of the player.</summary>
    Left,

    /// <summary>Next to the right side of the player.</summary>
    Right,

    /// <summary>Further behind, ready to take the place of another car.</summary>
    Reserve,

    /// <summary>In front of the player, slower than them.</summary>
    Ahead
}
