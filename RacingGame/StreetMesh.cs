using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame;

/// <summary>A part of the streets that is uploaded once.</summary>
/// <param name="Origin">The position of the mesh.</param>
/// <param name="Vertices">The corners.</param>
/// <param name="Indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
internal sealed record StreetMesh(WorldPosition Origin, StreetVertex[] Vertices, ushort[] Indices);
