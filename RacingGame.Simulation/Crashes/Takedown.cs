using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Crashes;

/// <param name="Kind">How the player did it.</param>
/// <param name="Victim">The wrecked car.</param>
public readonly record struct Takedown(TakedownKind Kind, Vehicle Victim);
