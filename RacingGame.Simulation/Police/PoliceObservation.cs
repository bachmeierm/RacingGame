namespace RacingGame.Simulation.Police;

/// <summary>What the police notices about the player in one step.</summary>
/// <param name="IsSeen">Whether any officer sees the player.</param>
/// <param name="HasOffended">Whether the player is speeding or ramming somebody.</param>
/// <param name="Distance">The distance to the nearest police car in meters.</param>
/// <param name="Speed">The speed of the player in m/s.</param>
/// <param name="Position">Where the player is.</param>
/// <param name="IsHidden">Whether the player is in a hiding place.</param>
/// <param name="IsInReach">Whether a police car is close enough to arrest a player who stands.</param>
public readonly record struct PoliceObservation(
    bool IsSeen,
    bool HasOffended,
    float Distance,
    float Speed,
    WorldPosition Position,
    bool IsHidden = false,
    bool IsInReach = false);
