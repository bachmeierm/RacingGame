using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>A beam or a post. An intact breakable guardrail consists of the parts that it breaks into.</summary>
/// <param name="Pose">The place in the intact guardrail. X points towards the road, Y up.</param>
/// <param name="HalfSize">Half of the edge lengths. Z runs along the road.</param>
/// <param name="Piece">The number of the <see cref="RailPiece"/>.</param>
/// <param name="IsPost">True for a post, false for a beam.</param>
public readonly record struct RailPart(Pose Pose, Vector3 HalfSize, int Piece, bool IsPost);
