using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;

namespace RacingGame.Simulation.Nature;

/// <summary>A plant or a rock at its place on the ground.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Variant">Which of the shapes of its kind it has, less than <see cref="VariantCount"/>.</param>
/// <param name="Position">Its foot on the ground.</param>
/// <param name="Yaw">The rotation around the vertical axis in radians.</param>
/// <param name="Scale">The size compared to an average one of its kind.</param>
public readonly record struct PlacedNature(
    NatureKind Kind,
    int Variant,
    WorldPosition Position,
    float Yaw,
    float Scale)
{
    /// <summary>The number of different shapes of each kind.</summary>
    public const int VariantCount = 3;

    // Smaller trees than this have a thin trunk.
    private const float MinSolidTreeScale = 0.8f;

    /// <summary>Whether it is a tree that a car knocks over.</summary>
    public bool IsSmallTree => Kind == NatureKind.StreetTree || (IsTree(Kind) && Scale < MinSolidTreeScale);

    /// <summary>
    /// Puts everything on the terrain. Leaves out what is outside of it or too close to the road, so it comes back when
    /// the road moves away.
    /// </summary>
    /// <param name="objects">The plants and rocks.</param>
    /// <param name="clearance">The distance to the road.</param>
    /// <param name="terrain">The terrain with the road cut into it.</param>
    public static PlacedNature[] Place(
        ReadOnlySpan<NatureObject> objects,
        RoadClearance clearance,
        HeightField terrain)
    {
        var result = new List<PlacedNature>(objects.Length);

        foreach (ref readonly var item in objects)
        {
            if (terrain.TryGetHeight(item.X, item.Z, out var height) &&
                clearance.Get(item.X, item.Z) >= GetMinClearance(item.Kind, item.Scale))
            {
                // Follows from the place, so that a plant keeps its shape when others are added or removed.
                var variant = (int)((uint)GetHash(item.X, item.Z) % VariantCount);
                result.Add(new PlacedNature(
                    item.Kind,
                    variant,
                    new WorldPosition(item.X, GetFootHeight(item, height, terrain), item.Z),
                    item.Yaw,
                    item.Scale));
            }
        }

        return [.. result];
    }

    /// <returns>The trunk of a small tree, which cars knock over.</returns>
    public StandingObject CreateTrunk() => new(
        RoadsideKind.SmallTree,
        new Pose(
            Position + Vector3.UnitY * StandingObject.GetHalfSize(RoadsideKind.SmallTree).Y,
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw)));

    /// <returns>True for everything with a trunk.</returns>
    public static bool IsTree(NatureKind kind) =>
        kind is NatureKind.Pine or NatureKind.DeadTree or NatureKind.Palm or NatureKind.Oak or
            NatureKind.StreetTree;

    /// <returns>The distance to the road that keeps cars and the view of the driver clear.</returns>
    public static float GetMinClearance(NatureKind kind, float scale) => kind switch
    {
        _ when IsTree(kind) => 1f + 2.5f * scale,
        NatureKind.Rock => 0.5f + 1.3f * scale,
        _ => 1f * scale
    };

    /// <summary>
    /// Wide things sink into a slope until their lower side touches the ground. A trunk is slender and long enough to
    /// reach it anyway.
    /// </summary>
    private static float GetFootHeight(in NatureObject item, float height, HeightField terrain)
    {
        if (IsTree(item.Kind))
        {
            return height;
        }

        var reach = 0.6f * item.Scale;

        foreach (var (x, z) in (ReadOnlySpan<(float, float)>)[(-reach, 0f), (reach, 0f), (0f, -reach), (0f, reach)])
        {
            if (terrain.TryGetHeight(item.X + x, item.Z + z, out var lower))
            {
                height = MathF.Min(height, lower);
            }
        }

        return height;
    }

    // Unlike System.HashCode, it is the same in every run.
    private static int GetHash(float x, float z)
    {
        var hash = (uint)BitConverter.SingleToInt32Bits(x) * 374761393 +
                   (uint)BitConverter.SingleToInt32Bits(z) * 668265263;
        hash = (hash ^ (hash >> 13)) * 1274126177;

        return (int)(hash ^ (hash >> 16));
    }
}
