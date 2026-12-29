using System.Numerics;
using System.Runtime.InteropServices;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Nature;

/// <summary>Creates the solid parts of nature: the trunks of the trees and the large rocks.</summary>
public static class NatureCollision
{
    /// <summary>The thickness of an average trunk near the ground, half of the edge length in meters.</summary>
    public const float TrunkRadius = 0.2f;

    // Smaller rocks are only visible. Cars would jump over them as if they were on a ramp.
    private const float MinSolidRockScale = 0.6f;

    // Higher than cars usually jump. The trunk starts below the ground, which may be steep.
    private const float TrunkHeight = 6f;
    private const float BuriedHeight = 1f;

    /// <returns>Up to two meshes, none if nothing is solid.</returns>
    public static List<TriangleMesh> Create(ReadOnlySpan<PlacedNature> objects)
    {
        var trunks = new Builder();
        var rocks = new Builder();
        var rockCorners = new Vector3[PlacedNature.VariantCount][];

        for (var i = 0; i < rockCorners.Length; i++)
        {
            rockCorners[i] = RockShape.CreateCorners(i);
        }

        foreach (ref readonly var item in objects)
        {
            if (item.Kind is NatureKind.Pine or NatureKind.DeadTree or NatureKind.Palm)
            {
                AddTrunk(trunks, item);
            }
            else if (item.Kind == NatureKind.Rock && item.Scale >= MinSolidRockScale)
            {
                rocks.Add(item, rockCorners[item.Variant], Icosphere.Indices);
            }
        }

        var result = new List<TriangleMesh>();
        trunks.AddTo(result, isLoose: true, blocksRays: false);
        rocks.AddTo(result, isLoose: false, blocksRays: true);

        return result;
    }

    private static void AddTrunk(Builder builder, in PlacedNature item)
    {
        ReadOnlySpan<Vector3> corners =
        [
            new(-TrunkRadius, -BuriedHeight, TrunkRadius), new(TrunkRadius, -BuriedHeight, TrunkRadius),
            new(TrunkRadius, -BuriedHeight, -TrunkRadius), new(-TrunkRadius, -BuriedHeight, -TrunkRadius),
            new(-TrunkRadius, TrunkHeight, TrunkRadius), new(TrunkRadius, TrunkHeight, TrunkRadius),
            new(TrunkRadius, TrunkHeight, -TrunkRadius), new(-TrunkRadius, TrunkHeight, -TrunkRadius)
        ];

        // Four sides and the top.
        ReadOnlySpan<int> indices =
        [
            0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7, 4, 5, 6, 4, 6, 7
        ];

        builder.Add(item, corners, indices);
    }

    /// <summary>Collects the triangles of many objects.</summary>
    private sealed class Builder
    {
        private readonly List<Vector3> vertices = [];
        private readonly List<int> indices = [];
        private WorldPosition? origin;

        public void Add(in PlacedNature item, ReadOnlySpan<Vector3> corners, ReadOnlySpan<int> cornerIndices)
        {
            origin ??= item.Position;
            var offset = item.Position - origin.Value;
            var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, item.Yaw);
            var first = vertices.Count;

            foreach (var corner in corners)
            {
                vertices.Add(offset + Vector3.Transform(corner * item.Scale, rotation));
            }

            foreach (var index in cornerIndices)
            {
                indices.Add(first + index);
            }
        }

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
}
