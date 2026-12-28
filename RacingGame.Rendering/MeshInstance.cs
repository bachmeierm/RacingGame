using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Mesh">The number returned by <see cref="Renderer.AddMesh"/>.</param>
/// <param name="Position">The origin of the mesh relative to the camera.</param>
public readonly record struct MeshInstance(int Mesh, Vector3 Position);
