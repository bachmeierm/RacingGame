namespace RacingGame.Simulation.Races;

/// <summary>
/// A place on the map in meters. The start, a gate or the finish of a sprint is on the closest street.
/// </summary>
public readonly record struct SprintPoint(float X, float Z);
