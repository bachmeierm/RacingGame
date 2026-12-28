using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>A piece of a mesh that broke in the last step.</summary>
/// <param name="Piece">The number of the piece.</param>
/// <param name="BodyIndex">The body that broke it.</param>
/// <param name="Position">Where the body hit the piece.</param>
/// <param name="Velocity">The velocity of the body before the impact.</param>
public readonly record struct BarrierBreak(int Piece, int BodyIndex, WorldPosition Position, Vector3 Velocity);
