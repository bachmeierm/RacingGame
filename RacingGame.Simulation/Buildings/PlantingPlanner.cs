using System.Numerics;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// Plants palms along the promenade and trees in gardens and parks. The same block always looks the same.
/// </summary>
public static class PlantingPlanner
{
    private const float PalmDistance = 13f;
    private const float PalmInset = 2.2f;

    // One plant in a garden for this part of the outline, in meters.
    private const float GardenPlantDistance = 5f;
    private const float GardenInset = 2.5f;
    private const float PineShare = 0.4f;

    // Trees in a park stand in a grid, but far from its corners.
    private const float ParkTreeDistance = 15f;
    private const float ParkTreeShift = 5f;
    private const float ParkTreeInset = 3f;
    private const float ParkTreeShare = 0.75f;

    // Between a plant and a wall.
    private const float WallDistance = 1.2f;

    /// <param name="network">The streets with their blocks.</param>
    /// <param name="points">The points of the plan that belong to the blocks.</param>
    /// <param name="buildings">The buildings of each block.</param>
    /// <param name="terrain">The ground with the streets cut into it.</param>
    public static PlacedNature[] Place(
        StreetNetwork network,
        ReadOnlySpan<BlockPoint> points,
        Building[][] buildings,
        HeightField terrain)
    {
        var result = new List<PlacedNature>();

        for (var i = 0; i < network.Blocks.Length; i++)
        {
            var block = network.Blocks[i];

            if (block.Point is not { } point)
            {
                continue;
            }

            var random = new Random((int)(points[point].X * 6133) ^ (int)(points[point].Z * 15101));
            var places = block.Style switch
            {
                BlockStyle.Promenade => GetPalms(block),
                BlockStyle.Villas => GetGardenPlants(block, random),
                BlockStyle.University => GetParkTrees(block, random),
                _ => []
            };

            foreach (var (kind, place) in places)
            {
                var position = network.Origin + new Vector3(place.X, 0f, place.Y);

                if (block.Contains(place.X, place.Y) && terrain.TryGetHeight(position.X, position.Z, out var height) &&
                    !Array.Exists(buildings[i], building => IsClose(building, position)))
                {
                    result.Add(new PlacedNature(
                        kind,
                        random.Next(PlacedNature.VariantCount),
                        position with { Y = height },
                        random.NextSingle() * MathF.Tau,
                        float.Lerp(0.8f, 1.2f, random.NextSingle())));
                }
            }
        }

        return [.. result];
    }

    private static IEnumerable<(NatureKind Kind, Vector2 Place)> GetPalms(StreetBlock block)
    {
        for (var i = 0; i < block.Outline.Length; i++)
        {
            var (from, to) = GetEdge(block, i);
            var length = Vector2.Distance(from, to);
            var count = (int)MathF.Round(length / PalmDistance);

            for (var j = 0; j < count; j++)
            {
                var along = (j + 0.5f) / count;
                yield return (NatureKind.Palm, Vector2.Lerp(from, to, along) + GetInwards(from, to) * PalmInset);
            }
        }
    }

    private static IEnumerable<(NatureKind Kind, Vector2 Place)> GetGardenPlants(StreetBlock block, Random random)
    {
        for (var i = 0; i < block.Outline.Length; i++)
        {
            var (from, to) = GetEdge(block, i);
            var count = (int)MathF.Round(Vector2.Distance(from, to) / GardenPlantDistance);

            for (var j = 0; j < count; j++)
            {
                var inset = GardenInset + random.NextSingle() * 28f;
                yield return (
                    random.NextSingle() < PineShare ? NatureKind.Pine : NatureKind.Bush,
                    Vector2.Lerp(from, to, random.NextSingle()) + GetInwards(from, to) * inset);
            }
        }
    }

    private static IEnumerable<(NatureKind Kind, Vector2 Place)> GetParkTrees(StreetBlock block, Random random)
    {
        var minimum = block.Outline.Aggregate(Vector3.Min);
        var maximum = block.Outline.Aggregate(Vector3.Max);

        for (var x = minimum.X; x < maximum.X; x += ParkTreeDistance)
        {
            for (var z = minimum.Z; z < maximum.Z; z += ParkTreeDistance)
            {
                var shift = new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * (2f * ParkTreeShift);
                var place = new Vector2(x, z) + shift;

                if (random.NextSingle() < ParkTreeShare && IsInside(block, place, ParkTreeInset))
                {
                    yield return (NatureKind.Oak, place);
                }
            }
        }
    }

    private static bool IsInside(StreetBlock block, Vector2 place, float inset) =>
        block.Contains(place.X - inset, place.Y) && block.Contains(place.X + inset, place.Y) &&
        block.Contains(place.X, place.Y - inset) && block.Contains(place.X, place.Y + inset);

    private static (Vector2 From, Vector2 To) GetEdge(StreetBlock block, int index)
    {
        var (from, to) = (block.Outline[index], block.Outline[(index + 1) % block.Outline.Length]);

        return (new Vector2(from.X, from.Z), new Vector2(to.X, to.Z));
    }

    /// <returns>The direction into the block, which is on the left of its outline.</returns>
    private static Vector2 GetInwards(Vector2 from, Vector2 to)
    {
        var along = Vector2.Normalize(to - from);

        return new Vector2(along.Y, -along.X);
    }

    private static bool IsClose(in Building building, WorldPosition position)
    {
        var offset = position - building.Position;

        return MathF.Abs(Vector3.Dot(offset, building.Side)) < building.HalfWidth + WallDistance &&
               MathF.Abs(Vector3.Dot(offset, building.Front)) < building.HalfDepth + WallDistance;
    }
}
