using RacingGame.Simulation.Progress;

namespace RacingGame.Cars;

/// <summary>What is visible of the player's car.</summary>
/// <param name="Style">Paint and parts.</param>
/// <param name="HoodOpening">From 0 for a closed hood to 1.</param>
/// <param name="HasTunedEngine">Whether the engine is not the one from the factory.</param>
/// <param name="HasTurbo">Whether there is a turbo beside it.</param>
internal readonly record struct PlayerCarLook(
    CarStyle Style, float HoodOpening, bool HasTunedEngine, bool HasTurbo)
{
    public static readonly PlayerCarLook Stock = new(CarStyle.Stock, 0f, HasTunedEngine: false, HasTurbo: false);
}
