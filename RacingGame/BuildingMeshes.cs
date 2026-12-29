using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>
/// Creates the visible shape of buildings. The walls match the collision, everything that sticks out begins above the
/// cars.
/// </summary>
internal static class BuildingMeshes
{
    private const float HotelFloorHeight = 3.3f;
    private const float HotelGroundFloor = 4.5f;
    private const float BalconyDepth = 1.3f;
    private const float RailingHeight = 1f;

    // Balconies end before the sides of the building.
    private const float BalconyMargin = 0.4f;

    // Small enough for 16 bit indices with the largest building behind it.
    private const int MaxVertexCount = 60_000;

    // Buildings with more taper stand at a corner.
    private const float MinCornerTaper = 2f;

    private const float CanopyHeight = 3.75f;
    private const float AwningHeight = 2.75f;

    private static readonly Vector3 RoofColor = new(0.05f, 0.05f, 0.052f);

    private static readonly Vector3[] TowerColors =
        [new(0.09f, 0.09f, 0.1f), new(0.2f, 0.18f, 0.16f), new(0.05f, 0.055f, 0.07f), new(0.15f, 0.075f, 0.05f)];

    private static readonly Vector3[] HouseColors =
    [
        new(0.58f, 0.42f, 0.2f), new(0.6f, 0.55f, 0.47f), new(0.5f, 0.24f, 0.13f), new(0.3f, 0.36f, 0.4f),
        new(0.38f, 0.38f, 0.22f)
    ];

    private static readonly Vector3[] HotelColors =
        [new(0.55f, 0.53f, 0.5f), new(0.55f, 0.36f, 0.33f), new(0.3f, 0.46f, 0.48f)];

    private static readonly Vector3[] HallColors =
        [new(0.16f, 0.19f, 0.22f), new(0.24f, 0.23f, 0.2f), new(0.1f, 0.15f, 0.2f)];

    private static readonly Vector3[] ContainerColors =
    [
        new(0.3f, 0.05f, 0.03f), new(0.03f, 0.1f, 0.25f), new(0.05f, 0.18f, 0.1f), new(0.4f, 0.16f, 0.03f),
        new(0.3f, 0.3f, 0.3f)
    ];

    private static readonly Vector3[] AwningColors =
        [new(0.35f, 0.03f, 0.03f), new(0.03f, 0.16f, 0.1f), new(0.05f, 0.08f, 0.25f), new(0.4f, 0.28f, 0.05f)];

    private static readonly Vector3[] GlowColors =
    [
        new(1f, 0.08f, 0.4f), new(0.05f, 0.65f, 1f), new(0.55f, 0.15f, 1f), new(0.1f, 1f, 0.55f),
        new(1f, 0.45f, 0.08f)
    ];

    private static readonly Vector3 CraneColor = new(0.42f, 0.2f, 0.02f);
    private static readonly Vector3 GardenWallColor = new(0.36f, 0.33f, 0.28f);
    private static readonly Vector3 WoodColor = new(0.1f, 0.06f, 0.04f);
    private static readonly Vector3 ConcreteColor = new(0.2f, 0.2f, 0.2f);

    /// <param name="buildings">The buildings of one block.</param>
    public static IEnumerable<BuildingMesh> Create(Building[] buildings)
    {
        BuildingMeshBuilder? builder = null;

        foreach (var building in buildings)
        {
            builder ??= new BuildingMeshBuilder(building.Position);
            AddBuilding(builder, building);

            if (builder.VertexCount > MaxVertexCount)
            {
                yield return builder.Build();
                builder = null;
            }
        }

        if (builder != null)
        {
            yield return builder.Build();
        }
    }

    private static void AddBuilding(BuildingMeshBuilder builder, in Building building)
    {
        builder.Begin(building);

        switch (building.Kind)
        {
            case BuildingKind.Tower:
                AddTower(builder, building);
                break;

            case BuildingKind.TownHouse:
                AddTownHouse(builder, building);
                break;

            case BuildingKind.Hotel:
                AddHotel(builder, building);
                break;

            case BuildingKind.Hall:
                AddHall(builder, building);
                break;

            case BuildingKind.Containers:
                var color = Pick(ContainerColors, building);
                builder.AddWalls(BuildingSurface.Container, color);
                builder.AddRoof(color, building.Height);
                break;

            case BuildingKind.Villa:
                AddVilla(builder, building);
                break;

            case BuildingKind.GardenWall:
                builder.AddWalls(BuildingSurface.Plain, GardenWallColor);
                builder.AddRoof(GardenWallColor, building.Height);
                break;

            case BuildingKind.YardWall:
                AddYardWall(builder, building);
                break;

            case BuildingKind.Fence:
                var sheet = Pick(ContainerColors, building) * 0.6f;
                builder.AddWalls(BuildingSurface.HallFacade, sheet);
                builder.AddRoof(sheet, building.Height);
                break;

            case BuildingKind.Crane:
                AddCrane(builder, building);
                break;

            default:
                throw new ArgumentException($"{building.Kind} is not a kind of building.");
        }

        AddSigns(builder, building);
    }

    private static void AddSigns(BuildingMeshBuilder builder, in Building building)
    {
        Span<BuildingSign> signs = stackalloc BuildingSign[BuildingSign.MaxCount];

        foreach (ref readonly var sign in signs[..BuildingSign.Create(building, signs)])
        {
            builder.AddSign(sign);
        }
    }

    // Neighbors in a row have different numbers here, whether divided by 3, 4 or 5. See RowPlanner.
    private static uint GetLook(in Building building) => building.Seed / 7;

    private static Vector3 Pick(Vector3[] colors, in Building building) =>
        colors[GetLook(building) % (uint)colors.Length] * (0.85f + building.Seed % 31 / 100f);

    private static void AddTower(BuildingMeshBuilder builder, in Building building)
    {
        const float minTierHeight = 26f;
        const float minFinHeight = 14f;
        const float finDistance = 3.6f;

        var color = Pick(TowerColors, building);
        var (width, height) = (building.HalfWidth, building.Height);
        var style = GetLook(building) % 5;
        var glow = GlowColors[building.Seed / 3 % GlowColors.Length];

        if (building.Taper > MinCornerTaper)
        {
            // Everybody sees corners from far away.
            builder.AddWalls(BuildingSurface.TowerFacade, color);
            builder.AddParapet(color, height);
            builder.AddRing(glow, height - 0.9f, height - 0.55f, -0.12f, 0.2f, BuildingSurface.Glow);
            builder.AddRing(glow, 5.1f, 5.3f, -0.12f, 0.2f, BuildingSurface.Glow);
        }
        else if (style == 1 && height > minTierHeight && building.Clearance == 0f)
        {
            // The upper floors stand back.
            var ledge = height * (0.45f + building.Seed % 4 * 0.08f);
            var inset = MathF.Min(width, building.HalfDepth) * 0.22f;
            builder.AddWalls(BuildingSurface.TowerFacade, color, -building.Foundation, ledge, inset: 0f);
            builder.AddParapet(color, ledge);
            builder.AddWalls(BuildingSurface.TowerFacade, color * 0.9f, ledge, height, inset);
            builder.AddParapet(color, height, inset);
        }
        else
        {
            builder.AddWalls(BuildingSurface.TowerFacade, color);
            builder.AddParapet(color, height);
        }

        if (style == 2 && height > minFinHeight)
        {
            // Pillars in front of the facade.
            var count = (int)(2f * width / finDistance);

            for (var i = 0; i <= count; i++)
            {
                var x = (width - 0.2f) * (2f * i / count - 1f);
                builder.AddBox(
                    new Vector3(x, (height + 6.4f) / 2f, building.HalfDepth + 0.2f),
                    new Vector3(0.18f, (height - 4.6f) / 2f, 0.2f),
                    color * 1.4f);
            }
        }
        else if (style == 3)
        {
            builder.AddBox(
                new Vector3(0f, height + 0.35f, building.HalfDepth + 0.06f),
                new Vector3(width, 0.14f, 0.08f),
                glow,
                BuildingSurface.Glow);
        }

        AddRoofTechnology(builder, building, color);

        if (building.Clearance == 0f && GetLook(building) % 3 != 0)
        {
            AddCanopy(builder, building, width * 0.75f, color * 0.6f);
        }
    }

    private static void AddRoofTechnology(BuildingMeshBuilder builder, in Building building, Vector3 color)
    {
        // The upper floors of some towers and the back of corner houses are smaller.
        var space = MathF.Min(building.HalfWidth - building.Taper, building.HalfWidth * 0.7f);

        if (space < 2f || building.HalfDepth < 4f)
        {
            return;
        }

        var side = (building.Seed % 3 - 1f) * space * 0.35f;

        if (building.Seed % 4 == 0)
        {
            // A water tank on legs.
            builder.AddBox(new Vector3(side, building.Height + 1f, 0f), new Vector3(0.9f, 1f, 0.9f), RoofColor);
            builder.AddBox(
                new Vector3(side, building.Height + 3.3f, 0f), new Vector3(1.4f, 1.3f, 1.4f), WoodColor);
        }
        else
        {
            // The housing of the elevators.
            var size = new Vector3(space * 0.45f, 1.8f, building.HalfDepth * 0.35f);
            builder.AddBox(new Vector3(side, building.Height + size.Y, 0f), size, color * 0.8f);
        }

        // A thin mast on the high ones.
        if (building.Height > 45f)
        {
            builder.AddBox(
                new Vector3(side, building.Height + 9f, 0f), new Vector3(0.12f, 6f, 0.12f), RoofColor);
        }
    }

    private static void AddTownHouse(BuildingMeshBuilder builder, in Building building)
    {
        const float maxFrontGableWidth = 6f;

        var color = Pick(HouseColors, building);
        var style = GetLook(building) % 4;
        builder.AddWalls(BuildingSurface.HouseFacade, color);

        if (building.Taper > 0.5f || style == 2)
        {
            builder.AddRing(color * 1.2f, building.Height - 0.35f, building.Height, -0.3f, 0.3f);
            builder.AddParapet(color, building.Height);
        }
        else if (style == 3 && building.HalfWidth < maxFrontGableWidth)
        {
            BuildingRoofs.AddFrontGable(builder, building, color);
        }
        else
        {
            BuildingRoofs.AddGable(builder, building, color);
        }

        if (building.Seed % 3 != 0)
        {
            // A chimney, higher than every roof.
            builder.AddBox(
                builder.GetCorner(0.5f, -0.4f, building.Height + 2f),
                new Vector3(0.35f, 2.2f, 0.35f),
                color * 0.7f);
        }

        if (building.Clearance > 0f)
        {
            AddArch(builder, building, color * 0.8f);
        }
        else if (building.Seed % 5 < 2)
        {
            AddAwning(builder, building);
        }
    }

    private static void AddHotel(BuildingMeshBuilder builder, in Building building)
    {
        var color = Pick(HotelColors, building);
        var glow = GlowColors[building.Seed / 3 % GlowColors.Length];
        var style = GetLook(building) % 4;
        builder.AddWalls(BuildingSurface.HotelFacade, color);
        builder.AddParapet(color, building.Height);

        var halfWidth = building.HalfWidth - BalconyMargin;
        var front = building.HalfDepth + BalconyDepth / 2f;

        for (var floor = HotelGroundFloor; floor + HotelFloorHeight < building.Height; floor += HotelFloorHeight)
        {
            if (floor < building.Clearance)
            {
                continue;
            }

            if (style == 1)
            {
                // Bands of light instead of balconies.
                builder.AddBox(
                    new Vector3(0f, floor, building.HalfDepth + 0.1f),
                    new Vector3(halfWidth, 0.22f, 0.12f),
                    color * 1.2f);
                builder.AddBox(
                    new Vector3(0f, floor, building.HalfDepth + 0.24f),
                    new Vector3(halfWidth, 0.06f, 0.03f),
                    glow,
                    BuildingSurface.Glow);
                continue;
            }

            builder.AddBox(
                new Vector3(0f, floor, front), new Vector3(halfWidth, 0.1f, BalconyDepth / 2f), color * 1.1f);
            builder.AddBox(
                new Vector3(0f, floor + 0.1f + RailingHeight / 2f, building.HalfDepth + BalconyDepth - 0.05f),
                new Vector3(halfWidth, RailingHeight / 2f, 0.05f),
                color * 0.6f);
        }

        if (style >= 2 && building.Clearance == 0f)
        {
            // A blade in the middle that rises above the roof, with light along its edge.
            var middle = (CanopyHeight + building.Height + 4.5f) / 2f;
            var halfHeight = (building.Height + 4.5f - CanopyHeight) / 2f;
            builder.AddBox(
                new Vector3(0f, middle, building.HalfDepth + 0.9f),
                new Vector3(0.7f, halfHeight, 0.95f),
                color * 1.25f);
            builder.AddBox(
                new Vector3(0f, middle, building.HalfDepth + 1.9f),
                new Vector3(0.08f, halfHeight, 0.06f),
                glow,
                BuildingSurface.Glow);
        }

        if (building.Clearance == 0f)
        {
            AddCanopy(builder, building, MathF.Min(building.HalfWidth * 0.4f, 5f), color * 0.8f);
        }
    }

    private static void AddHall(BuildingMeshBuilder builder, in Building building)
    {
        const float teethPitch = 0.45f;

        var color = Pick(HallColors, building);

        if (building.Clearance > 0f)
        {
            // The beam above a gate.
            builder.AddWalls(BuildingSurface.Plain, CraneColor);
            builder.AddRoof(CraneColor, building.Height);
            return;
        }

        builder.AddWalls(BuildingSurface.HallFacade, color);

        if (building.Taper > 0.5f || GetLook(building) % 4 < 2)
        {
            builder.AddParapet(color, building.Height);
            return;
        }

        // A saw-tooth roof.
        var (width, depth, height) = (building.HalfWidth, building.HalfDepth, building.Height);
        var count = Math.Max((int)(width / 4f), 1);
        var length = 2f * width / count;
        var rise = length * teethPitch;

        for (var i = 0; i < count; i++)
        {
            var (left, right) = (-width + i * length, -width + (i + 1) * length);
            builder.AddFlat(
                new(right, height, depth), new(right, height, -depth), new(left, height + rise, -depth),
                new(left, height + rise, depth), RoofColor);
            builder.AddFlat(
                new(left, height, -depth), new(left, height, depth), new(left, height + rise, depth),
                new(left, height + rise, -depth), color * 1.3f);
            builder.AddTriangle(
                new(left, height, depth), new(right, height, depth), new(left, height + rise, depth), color);
            builder.AddTriangle(
                new(right, height, -depth), new(left, height, -depth), new(left, height + rise, -depth), color);
        }
    }

    private static void AddVilla(BuildingMeshBuilder builder, in Building building)
    {
        var color = Pick(HouseColors, building);
        builder.AddWalls(BuildingSurface.VillaFacade, color);

        // Half of them are modern with a flat roof.
        if (building.Seed % 2 == 0)
        {
            builder.AddBox(
                new Vector3(0f, building.Height + 0.15f, 0.4f),
                new Vector3(building.HalfWidth + 0.7f, 0.15f, building.HalfDepth + 0.9f),
                new Vector3(0.5f));
        }
        else
        {
            BuildingRoofs.AddHip(builder, building);
        }
    }

    private static void AddYardWall(BuildingMeshBuilder builder, in Building building)
    {
        var color = Pick(HouseColors, building) * 0.7f;
        builder.AddWalls(BuildingSurface.Plain, color);

        // The coping ends with the wall, because the next piece has its own.
        builder.AddBox(
            new Vector3(0f, building.Height + 0.08f, 0f),
            new Vector3(building.HalfWidth, 0.08f, building.HalfDepth + 0.08f),
            ConcreteColor);
    }

    /// <summary>A tower crane with its arm to the front.</summary>
    private static void AddCrane(BuildingMeshBuilder builder, in Building building)
    {
        var (width, height) = (building.HalfWidth, building.Height);
        var arm = height * 0.9f;
        builder.AddWalls(BuildingSurface.Lattice, CraneColor);
        builder.AddRoof(CraneColor, height);
        builder.AddBox(new Vector3(0f, height + 1.2f, arm / 2f), new Vector3(0.5f, 0.5f, arm / 2f), CraneColor);
        builder.AddBox(new Vector3(0f, height + 1.2f, -5f), new Vector3(0.6f, 0.4f, 5f), CraneColor);
        builder.AddBox(new Vector3(0f, height + 0.2f, -8.5f), new Vector3(1.2f, 1.4f, 1.3f), RoofColor);
        builder.AddBox(new Vector3(0f, height + 4f, 0f), new Vector3(0.35f, 4f, 0.35f), CraneColor);
        builder.AddBox(
            new Vector3(width + 0.9f, height - 0.8f, 0.6f), new Vector3(0.9f, 1.2f, 1.1f), new Vector3(0.3f));

        // The rope with its hook, high above everything.
        var hook = height * (0.45f + building.Seed % 10 * 0.03f);
        builder.AddBox(
            new Vector3(0f, (height + hook) / 2f, arm * 0.7f),
            new Vector3(0.05f, (height - hook) / 2f, 0.05f),
            RoofColor);
        builder.AddBox(new Vector3(0f, hook, arm * 0.7f), new Vector3(0.35f, 0.5f, 0.35f), CraneColor);
    }

    /// <summary>A roof above the sidewalk in front of the entrance.</summary>
    private static void AddCanopy(BuildingMeshBuilder builder, in Building building, float halfWidth, Vector3 color)
    {
        const float depth = 1.5f;

        builder.AddBox(
            new Vector3(0f, CanopyHeight, building.HalfDepth + depth / 2f),
            new Vector3(halfWidth, 0.12f, depth / 2f),
            color);

        // Light for those who wait below.
        builder.AddBox(
            new Vector3(0f, CanopyHeight - 0.14f, building.HalfDepth + depth - 0.2f),
            new Vector3(halfWidth - 0.1f, 0.03f, 0.06f),
            new Vector3(1f, 0.8f, 0.55f),
            BuildingSurface.Glow);
    }

    /// <summary>A sloped cloth above the window of a shop.</summary>
    private static void AddAwning(BuildingMeshBuilder builder, in Building building)
    {
        const float depth = 1.3f;
        const float drop = 0.55f;

        var color = AwningColors[building.Seed / 5 % AwningColors.Length];
        var halfWidth = building.HalfWidth - 0.7f;
        var (wall, edge) = (building.HalfDepth + 0.02f, building.HalfDepth + depth);
        Vector3 left = new(-halfWidth, AwningHeight, wall);
        Vector3 right = new(halfWidth, AwningHeight, wall);
        Vector3 leftEdge = new(-halfWidth, AwningHeight - drop, edge);
        Vector3 rightEdge = new(halfWidth, AwningHeight - drop, edge);

        builder.AddFlat(leftEdge, rightEdge, right, left, color);
        builder.AddFlat(rightEdge, leftEdge, left, right, color * 0.5f);
        builder.AddTriangle(left, leftEdge, left - new Vector3(0f, drop, 0f), color);
        builder.AddTriangle(right, right - new Vector3(0f, drop, 0f), rightEdge, color);
    }

    /// <summary>Slanted corners below the ceiling of a passage.</summary>
    private static void AddArch(BuildingMeshBuilder builder, in Building building, Vector3 color)
    {
        const float width = 1.4f;
        const float rise = 1.1f;

        var (depth, top) = (building.HalfDepth, building.Clearance);

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            var outer = side * building.HalfWidth;
            var inner = outer - side * width;
            Vector3 low = new(outer, top - rise, depth);
            Vector3 high = new(inner, top, depth);
            Vector3 corner = new(outer, top, depth);
            var back = new Vector3(0f, 0f, 2f * depth);

            if (side < 0f)
            {
                builder.AddTriangle(low, high, corner, color);
                builder.AddTriangle(low - back, corner - back, high - back, color);
                builder.AddFlat(low - back, high - back, high, low, color);
            }
            else
            {
                builder.AddTriangle(low, corner, high, color);
                builder.AddTriangle(low - back, high - back, corner - back, color);
                builder.AddFlat(low, high, high - back, low - back, color);
            }
        }
    }
}
