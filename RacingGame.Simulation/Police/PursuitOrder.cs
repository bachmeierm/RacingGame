namespace RacingGame.Simulation.Police;

/// <summary>What a pursuer does in the next step.</summary>
/// <param name="IsSeeing">Whether this car sees the player now.</param>
/// <param name="Place">Where it drives.</param>
/// <param name="CanRam">Whether it may hit the player on purpose.</param>
internal readonly record struct PursuitOrder(bool IsSeeing, PursuitPlace Place, bool CanRam);
