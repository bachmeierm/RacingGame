using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>A point where a body touches an obstacle or may touch it during the current step.</summary>
/// <param name="Offset">The point relative to the center of the body.</param>
/// <param name="Normal">Points from the obstacle to the body.</param>
/// <param name="Separation">The distance along the normal, negative if the body penetrates.</param>
/// <param name="Piece">See <see cref="Triangle"/>.</param>
/// <param name="IsLoose">See <see cref="RayHit"/>.</param>
internal readonly record struct Contact(
    Vector3 Offset,
    Vector3 Normal,
    float Separation,
    int Piece = Triangle.NoPiece,
    bool IsLoose = false);
