namespace RacingGame.Simulation.Vehicles;

/// <summary>Controls a vehicle, no matter whether a player, an AI or a test drives.</summary>
/// <param name="Throttle">From 0 to 1.</param>
/// <param name="Brake">From 0 to 1. Drives backwards once the vehicle stands.</param>
/// <param name="Steering">From -1 (left) to 1 (right).</param>
/// <param name="Handbrake">Lets the rear wheels slide to start a drift.</param>
/// <param name="Boost">Uses the stored boost.</param>
/// <param name="Burnout">Holds the vehicle in its place, and the throttle only spins its rear wheels.</param>
public readonly record struct VehicleInput(
    float Throttle,
    float Brake,
    float Steering,
    bool Handbrake = false,
    bool Boost = false,
    bool Burnout = false);
