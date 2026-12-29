using RacingGame.Rendering;

namespace RacingGame;

/// <summary>How a plant or a rock looks, relative to the ground below it.</summary>
/// <param name="Vertices">The corners.</param>
/// <param name="Indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
internal sealed record NatureShape(MeshVertex[] Vertices, ushort[] Indices);
