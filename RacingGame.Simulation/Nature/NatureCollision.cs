using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Nature;

/// <summary>Creates the solid parts of nature: the thick trunks and the large rocks.</summary>
public static class NatureCollision
{
    /// <summary>The thickness of an average trunk near the ground, half of the edge length in meters.</summary>
    public const float TrunkRadius = 0.2f;

    // Smaller rocks are only visible. Cars would jump over them as if they were on a ramp.
    private const float MinSolidRockScale = 0.6f;

    /// <returns>Up to two meshes, none if nothing is solid.</returns>
    public static List<TriangleMesh> Create(ReadOnlySpan<PlacedNature> objects)
    {
        var trunks = new MeshCollector();
        var rocks = new MeshCollector();
        var rockCorners = new Vector3[PlacedNature.VariantCount][];

        for (var i = 0; i < rockCorners.Length; i++)
        {
            rockCorners[i] = RockShape.CreateCorners(i);
        }

        foreach (ref readonly var item in objects)
        {
            var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, item.Yaw);

            if (item.IsSmallTree)
            {
                continue;
            }

            if (PlacedNature.IsTree(item.Kind))
            {
                trunks.AddPost(item.Position, rotation, item.Scale, TrunkRadius);
            }
            else if (item.Kind == NatureKind.Rock && item.Scale >= MinSolidRockScale)
            {
                rocks.Add(item.Position, rotation, item.Scale, rockCorners[item.Variant], Icosphere.Indices);
            }
        }

        var result = new List<TriangleMesh>();
        trunks.AddTo(result, isLoose: true, blocksRays: false);
        rocks.AddTo(result, isLoose: false, blocksRays: true);

        return result;
    }
}
