namespace RacingGame.Simulation.Navigation;

/// <summary>A place on a <see cref="RoadMap"/>.</summary>
/// <param name="Way">The index of the way.</param>
/// <param name="Sample">The index of the cross-section, counted from the start of the way.</param>
public readonly record struct MapPlace(int Way, int Sample);
