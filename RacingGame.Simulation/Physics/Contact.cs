using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>A point where a body touches the static world or may touch it during the current step.</summary>
/// <param name="Offset">The point relative to the center of the body.</param>
/// <param name="Normal">Points from the static world to the body.</param>
/// <param name="Separation">The distance along the normal, negative if the body penetrates.</param>
internal readonly record struct Contact(Vector3 Offset, Vector3 Normal, float Separation);
