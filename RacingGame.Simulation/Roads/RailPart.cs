using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>A box of a breakable guardrail. An intact guardrail consists of the parts that it breaks into.</summary>
/// <param name="Pose">The place in the intact guardrail.</param>
/// <param name="HalfSize">Half of the edge lengths. Z points along the road.</param>
/// <param name="Piece">The number of the <see cref="RailPiece"/>.</param>
/// <param name="IsUpper">True for the upper half of the guardrail.</param>
public readonly record struct RailPart(Pose Pose, Vector3 HalfSize, int Piece, bool IsUpper);
