namespace RacingGame.Simulation.Vehicles;

/// <param name="Drive">The force of the engine in N, negative backwards.</param>
/// <param name="Brake">The force in N that slows down the vehicle in any direction.</param>
internal readonly record struct WheelDemand(float Drive, float Brake);
