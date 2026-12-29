using System.Numerics;

namespace RacingGame.Simulation.Roadside;

/// <summary>A vehicle that has hit a roadside object in the last step.</summary>
/// <param name="Object">The index of the object.</param>
/// <param name="Vehicle">The index of the vehicle.</param>
/// <param name="Position">Where the vehicle hit it.</param>
/// <param name="Velocity">The velocity of the vehicle there before the impact.</param>
public readonly record struct KnockOver(int Object, int Vehicle, WorldPosition Position, Vector3 Velocity);
