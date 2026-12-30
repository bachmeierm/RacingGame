using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>A place where a body touched the static world or another body in the last step.</summary>
/// <param name="Position">The place in the world.</param>
/// <param name="Normal">Points from the surface to the body.</param>
/// <param name="Velocity">How the body moves along the surface there, relative to it, in m/s.</param>
/// <param name="Impulse">How hard the surface pushed the body away during the step, in Ns.</param>
/// <param name="IsLoose">See <see cref="RayHit"/>.</param>
/// <param name="OtherBody">
/// The index of the body on the other side, negative for the static world. The first bodies are the vehicles.
/// </param>
public readonly record struct SurfaceContact(
    WorldPosition Position,
    Vector3 Normal,
    Vector3 Velocity,
    float Impulse,
    bool IsLoose,
    int OtherBody);
