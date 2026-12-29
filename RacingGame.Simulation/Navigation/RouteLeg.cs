namespace RacingGame.Simulation.Navigation;

/// <summary>A part of a route that stays on one street.</summary>
/// <param name="Way">The index of the way.</param>
/// <param name="First">The first cross-section, counted from the start of the way.</param>
/// <param name="Last">The last cross-section, not before the first one.</param>
public readonly record struct RouteLeg(int Way, int First, int Last);
