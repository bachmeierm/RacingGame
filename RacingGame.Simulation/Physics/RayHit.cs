using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <param name="Distance">The distance from the origin of the ray.</param>
/// <param name="Normal">The normal of the surface.</param>
public readonly record struct RayHit(float Distance, Vector3 Normal);
