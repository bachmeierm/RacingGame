using System.Numerics;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// Plants palms along the promenade, trees along the streets and in gardens and parks, hedges, and ivy on walls. The
/// same block always looks the same.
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

    // Squares have a pavement and fewer trees.
    private const float SquareTreeShare = 0.4f;

    // Between a plant and a wall.
    private const float WallDistance = 1.2f;

    // Trees on a sidewalk stand beside the curb. Only some streets have them.
    private const float MinTreeSidewalkWidth = 3f;
    private const float StreetTreeDistance = 17f;
    private const float StreetTreeInset = 0.75f;
    private const float StreetTreeEndDistance = 12f;
    private const float StreetTreeShare = 0.65f;
    private const float LampDistance = 3.5f;

    // The hedge grows behind the wall of a garden and looks over it.
    private const float HedgeShare = 0.45f;
    private const float HedgeDistance = 0.65f;
    private const float HedgeScale = 2.1f;

    private const float WallIvyShare = 0.3f;
    private const float HouseIvyShare = 0.3f;
    private const float MinHouseIvySize = 3f;
    private const float MaxHouseIvySize = 6f;

    // The width of ivy compared to its height, including its lean.
    private const float IvyHalfWidth = 1.3f;

    /// <param name="network">The streets with their blocks.</param>
    /// <param name="points">The points of the plan that belong to the blocks.</param>
    /// <param name="buildings">The buildings of each block.</param>
    /// <param name="terrain">The ground with the streets cut into it.</param>
    /// <param name="lamps">The lamps on the sidewalks.</param>
    public static PlacedNature[] Place(
        StreetNetwork network,
        ReadOnlySpan<BlockPoint> points,
        Building[][] buildings,
        HeightField terrain,
        ReadOnlySpan<StandingObject> lamps)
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
                BlockStyle.OldTown or BlockStyle.Neon or BlockStyle.Promenade when points[point].IsOpen =>
                    GetParkTrees(block, random, NatureKind.StreetTree, SquareTreeShare),
                BlockStyle.Promenade => GetPalms(block),
                BlockStyle.Villas => GetGardenPlants(block, random),
                BlockStyle.University => GetParkTrees(block, random, NatureKind.Oak, ParkTreeShare),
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

            AddWallPlants(result, buildings[i], random);
        }

        AddStreetTrees(result, network, lamps);

        return [.. result];
    }

    /// <summary>Adds hedges behind the walls of gardens and ivy in front of walls and houses.</summary>
    private static void AddWallPlants(List<PlacedNature> result, Building[] buildings, Random random)
    {
        foreach (ref readonly var building in buildings.AsSpan())
        {
            var yaw = MathF.Atan2(building.Front.X, building.Front.Z);
            var variant = random.Next(PlacedNature.VariantCount);

            if (building.Kind == BuildingKind.GardenWall)
            {
                if (random.NextSingle() < HedgeShare)
                {
                    var place = building.Position + building.Front * -(building.HalfDepth + HedgeDistance);
                    result.Add(new PlacedNature(NatureKind.Hedge, variant, place, yaw, HedgeScale));
                }

                if (random.NextSingle() < WallIvyShare)
                {
                    AddIvy(result, building, variant, along: 0f, building.Height);
                }
            }
            else if (building.Kind is BuildingKind.TownHouse or BuildingKind.College &&
                     random.NextSingle() < HouseIvyShare)
            {
                // Must not grow beyond the edges of the front.
                var size = MathF.Min(
                    float.Lerp(MinHouseIvySize, MaxHouseIvySize, random.NextSingle()),
                    MathF.Min(building.HalfWidth / IvyHalfWidth, building.Height));
                var room = 1f - size * IvyHalfWidth / building.HalfWidth;
                AddIvy(result, building, variant, along: (random.NextSingle() * 2f - 1f) * room, size);
            }
        }
    }

    private static void AddIvy(
        List<PlacedNature> result, in Building building, int variant, float along, float height) => result.Add(
        new PlacedNature(
            NatureKind.Ivy,
            variant,
            building.Position + building.GetOffset(along, ahead: 1f),
            MathF.Atan2(building.Front.X, building.Front.Z),
            height));

    private static void AddStreetTrees(
        List<PlacedNature> result, StreetNetwork network, ReadOnlySpan<StandingObject> lamps)
    {
        foreach (var street in network.Streets)
        {
            var road = street.Road;
            var start = road.Samples[0].Center;
            var random = new Random((int)(start.X * 7919) ^ (int)(start.Z * 10007));

            if (street.IsCountryRoad || street.Line.SidewalkWidth < MinTreeSidewalkWidth ||
                random.NextSingle() > StreetTreeShare)
            {
                continue;
            }

            for (var distance = StreetTreeEndDistance;
                 distance < road.Length - StreetTreeEndDistance;
                 distance += StreetTreeDistance)
            {
                AddStreetTree(result, network, road.GetSampleAt(distance), isLeft: true, lamps, random);
                AddStreetTree(result, network, road.GetSampleAt(distance), isLeft: false, lamps, random);
            }
        }
    }

    private static void AddStreetTree(
        List<PlacedNature> result,
        StreetNetwork network,
        in RoadSample sample,
        bool isLeft,
        ReadOnlySpan<StandingObject> lamps,
        Random random)
    {
        var place = sample.Center + sample.Right * ((sample.Width / 2f + StreetTreeInset) * (isLeft ? -1f : 1f)) +
                    Vector3.UnitY * CurbPoint.CurbHeight;

        if (network.GetBlockStyle(sample, isLeft) is not
            (BlockStyle.Neon or BlockStyle.OldTown or BlockStyle.University or BlockStyle.Villas))
        {
            return;
        }

        foreach (ref readonly var lamp in lamps)
        {
            var offset = lamp.Pose.Position - place;

            if (new Vector2(offset.X, offset.Z).Length() < LampDistance)
            {
                return;
            }
        }

        result.Add(new PlacedNature(
            NatureKind.StreetTree,
            random.Next(PlacedNature.VariantCount),
            place,
            random.NextSingle() * MathF.Tau,
            float.Lerp(0.95f, 1.25f, random.NextSingle())));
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

    private static IEnumerable<(NatureKind Kind, Vector2 Place)> GetParkTrees(
        StreetBlock block, Random random, NatureKind kind, float share)
    {
        var minimum = block.Outline.Aggregate(Vector3.Min);
        var maximum = block.Outline.Aggregate(Vector3.Max);

        for (var x = minimum.X; x < maximum.X; x += ParkTreeDistance)
        {
            for (var z = minimum.Z; z < maximum.Z; z += ParkTreeDistance)
            {
                var shift = new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * (2f * ParkTreeShift);
                var place = new Vector2(x, z) + shift;

                if (random.NextSingle() < share && IsInside(block, place, ParkTreeInset))
                {
                    yield return (kind, place);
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
