namespace RacingGame.Simulation.Races;

/// <summary>
/// A place on the map in meters. The start, a gate or the finish of a street race is on the closest street.
/// </summary>
public readonly record struct RacePoint(float X, float Z);
