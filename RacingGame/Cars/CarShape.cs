using RacingGame.Rendering;

namespace RacingGame.Cars;

/// <summary>The triangles of a body or a wheel.</summary>
/// <param name="Vertices">The corners.</param>
/// <param name="Indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
internal sealed record CarShape(CarVertex[] Vertices, ushort[] Indices);
