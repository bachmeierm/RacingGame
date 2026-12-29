using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame;

/// <summary>The buildings of a block, which are uploaded once.</summary>
/// <param name="Origin">The position of the mesh.</param>
/// <param name="Vertices">The corners.</param>
/// <param name="Indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
internal sealed record BuildingMesh(WorldPosition Origin, BuildingVertex[] Vertices, ushort[] Indices);
