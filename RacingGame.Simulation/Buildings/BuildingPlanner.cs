using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// Fills blocks with buildings. The same block always gets the same ones, because all random numbers follow from its
/// <see cref="BlockPoint"/>.
/// </summary>
public static class BuildingPlanner
{
    // The walls reach at least this far into the ground.
    private const float MinFoundation = 1f;

    /// <param name="network">The streets with their blocks. Blocks without a style stay empty.</param>
    /// <param name="points">The points of the plan that belong to the blocks.</param>
    /// <param name="terrain">The ground with the streets cut into it.</param>
    /// <param name="settings">The rules for each style.</param>
    /// <returns>
    /// The buildings of each block in the order of the blocks, followed by those that span the streets.
    /// </returns>
    public static Building[][] Place(
        StreetNetwork network,
        BlockPoint[] points,
        HeightField terrain,
        BuildingSettings settings)
    {
        var result = new Building[network.Blocks.Length][];

        // The blocks do not depend on each other.
        Parallel.For(0, result.Length, i =>
        {
            var block = network.Blocks[i];
            result[i] = block.Point is { } point
                ? FillBlock(block, points[point], network.Landmarks, network.Origin, terrain, settings)
                : [];
        });

        return [.. result, StreetSpanPlanner.Place(network, result)];
    }

    private static Building[] FillBlock(
        StreetBlock block,
        in BlockPoint point,
        ReadOnlySpan<Landmark> landmarks,
        WorldPosition origin,
        HeightField terrain,
        BuildingSettings settings)
    {
        // Not GetHashCode, which may change with the version of .NET.
        var random = new Random((int)(point.X * 7919) ^ (int)(point.Z * 104729));
        var plan = new LotPlan(block, random);

        foreach (var landmark in landmarks)
        {
            var place = new WorldPosition(landmark.X, 0, landmark.Z) - origin;
            var parts = LandmarkLots.Create(landmark, new Vector2(place.X, place.Z));

            // One that belongs to another block does not fit into this one.
            if (Array.TrueForAll(parts, part => plan.IsInside(part, margin: 0f)))
            {
                plan.Lots.AddRange(parts);
            }
        }

        var lots = new LotFinder(plan);
        var rules = settings.GetRules(point.Style);

        switch (point.Style)
        {
            case BlockStyle.University when point.IsOpen:
                lots.LineStreets(BuildingKind.College, settings.Campus);
                break;

            case var _ when point.IsOpen:
                break;

            case BlockStyle.Neon:
                CloseStreets(BuildingKind.Tower, BuildingKind.YardWall);
                lots.FillCourtyard(BuildingKind.Tower, rules);
                break;

            case BlockStyle.OldTown:
                CloseStreets(BuildingKind.TownHouse, BuildingKind.YardWall);
                lots.FillCourtyard(BuildingKind.TownHouse, rules);
                break;

            case BlockStyle.Promenade:
                CloseStreets(BuildingKind.Hotel, BuildingKind.YardWall);
                break;

            case BlockStyle.Harbor:
                CloseStreets(BuildingKind.Hall, BuildingKind.Fence);
                lots.AddCranes();
                lots.StackContainers();
                break;

            case BlockStyle.Villas:
                lots.LineStreets(BuildingKind.Villa, rules);
                lots.AddGardenWalls();
                break;

            case BlockStyle.Chinatown:
                CloseStreets(BuildingKind.ShopHouse, BuildingKind.YardWall);
                lots.FillCourtyard(BuildingKind.ShopHouse, rules);
                break;

            case BlockStyle.University:
                CloseStreets(BuildingKind.College, BuildingKind.YardWall);
                break;

            default:
                throw new ArgumentException($"{point.Style} is not a style.");
        }

        return [.. plan.Lots.Select(lot => CreateBuilding(lot, origin, terrain))];

        void CloseStreets(BuildingKind kind, BuildingKind wall) =>
            new RowPlanner(plan, kind, wall, rules).CloseStreets();
    }

    private static Building CreateBuilding(in Lot lot, WorldPosition origin, HeightField terrain)
    {
        var center = new Vector3(lot.Center.X, 0f, lot.Center.Y);
        var front = new Vector3(lot.Front.X, 0f, lot.Front.Y);
        var building = new Building(
            lot.Kind, default, front, lot.HalfWidth, lot.HalfDepth, lot.Height, Foundation: 0f, lot.Seed)
        {
            Taper = lot.Taper,
            Clearance = lot.Clearance
        };
        var floor = GetHeight(building.GetOffset(0f, 1f));
        var lowest = floor;

        for (var along = -1; along <= 1; along++)
        {
            for (var ahead = -1; ahead <= 1; ahead++)
            {
                lowest = Math.Min(lowest, GetHeight(building.GetOffset(along, ahead)));
            }
        }

        return building with
        {
            Position = (origin + center) with { Y = floor },
            Foundation = floor - lowest + MinFoundation
        };

        float GetHeight(Vector3 offset)
        {
            var place = origin + center + offset;

            return terrain.TryGetHeight(place.X, place.Z, out var height)
                ? height
                : throw new ArgumentException($"There is no terrain below the building at {place}.");
        }
    }
}
