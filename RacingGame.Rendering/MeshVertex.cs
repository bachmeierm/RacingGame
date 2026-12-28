using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Position">The position relative to the origin of the mesh.</param>
/// <param name="Normal">The normalized direction that the surface faces.</param>
/// <remarks>Must match Mesh.hlsl.</remarks>
public readonly record struct MeshVertex(Vector3 Position, Vector3 Normal);
