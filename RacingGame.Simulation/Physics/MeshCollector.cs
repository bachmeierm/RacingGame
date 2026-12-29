using System.Numerics;
using System.Runtime.InteropServices;

namespace RacingGame.Simulation.Physics;

/// <summary>Collects the triangles of many solid objects for one mesh.</summary>
internal sealed class MeshCollector
{
    // Higher than cars usually jump. Posts start below the ground, which may be steep.
    private const float PostHeight = 6f;
    private const float BuriedHeight = 1f;

    private readonly List<Vector3> vertices = [];
    private readonly List<int> indices = [];
    private WorldPosition? origin;

    public void Add(
        WorldPosition position,
        Quaternion rotation,
        float scale,
        ReadOnlySpan<Vector3> corners,
        ReadOnlySpan<int> cornerIndices)
    {
        origin ??= position;
        var offset = position - origin.Value;
        var first = vertices.Count;

        foreach (var corner in corners)
        {
            vertices.Add(offset + Vector3.Transform(corner * scale, rotation));
        }

        foreach (var index in cornerIndices)
        {
            indices.Add(first + index);
        }
    }

    /// <summary>Adds the trunk of a tree or the pole of a lamp.</summary>
    /// <param name="foot">Where it leaves the ground.</param>
    /// <param name="rotation">Its direction.</param>
    /// <param name="scale">A factor for all sizes.</param>
    /// <param name="radius">Half of the edge length in meters.</param>
    public void AddPost(WorldPosition foot, Quaternion rotation, float scale, float radius)
    {
        ReadOnlySpan<Vector3> corners =
        [
            new(-radius, -BuriedHeight, radius), new(radius, -BuriedHeight, radius),
            new(radius, -BuriedHeight, -radius), new(-radius, -BuriedHeight, -radius),
            new(-radius, PostHeight, radius), new(radius, PostHeight, radius),
            new(radius, PostHeight, -radius), new(-radius, PostHeight, -radius)
        ];

        // Four sides and the top.
        ReadOnlySpan<int> cornerIndices =
        [
            0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7, 4, 5, 6, 4, 6, 7
        ];

        Add(foot, rotation, scale, corners, cornerIndices);
    }

    /// <summary>Adds the mesh to a list, unless nothing was collected.</summary>
    /// <param name="meshes">Receives the mesh.</param>
    /// <param name="isLoose">Whether wheels find little grip on it.</param>
    /// <param name="blocksRays">Whether it hides what is behind it.</param>
    public void AddTo(List<TriangleMesh> meshes, bool isLoose, bool blocksRays)
    {
        if (origin is not { } position)
        {
            return;
        }

        var loose = new bool[indices.Count / 3];
        Array.Fill(loose, isLoose);
        meshes.Add(new TriangleMesh(
            position, CollectionsMarshal.AsSpan(vertices), CollectionsMarshal.AsSpan(indices), loose)
        {
            BlocksRays = blocksRays
        });
    }
}
