using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame;

/// <summary>An immovable mesh that is uploaded once.</summary>
/// <param name="Origin">The position of the mesh.</param>
/// <param name="Vertices">The corners.</param>
/// <param name="Indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
/// <param name="HasGrid">Draws the grid of the ground on top of the colors.</param>
internal sealed record SceneMesh(WorldPosition Origin, MeshVertex[] Vertices, ushort[] Indices, bool HasGrid)
{
    /// <summary>Fewer triangles for the shadows of distant things, or none if there are few anyway.</summary>
    public ushort[] CoarseIndices { get; init; } = [];
}
