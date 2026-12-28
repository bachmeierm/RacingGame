using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>An immovable part of the world.</summary>
/// <param name="Pose">The position of the center and the orientation.</param>
/// <param name="HalfSize">Half of the edge lengths.</param>
public readonly record struct StaticBox(Pose Pose, Vector3 HalfSize);
