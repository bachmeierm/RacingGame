using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Creates the houses of Chinatown and what hangs above its streets.</summary>
internal static class ChinatownShapes
{
    private const float ShopHeight = 5f;
    private const float FloorHeight = 3.1f;

    private static readonly Vector3 Lacquer = new(0.32f, 0.02f, 0.015f);
    private static readonly Vector3 Gold = new(0.55f, 0.32f, 0.06f);
    private static readonly Vector3 RopeColor = new(0.03f, 0.03f, 0.03f);
    private static readonly Vector3 PaperColor = new(0.8f, 0.035f, 0.012f);

    private static readonly Vector3[] WallColors =
    [
        new(0.3f, 0.05f, 0.035f), new(0.42f, 0.3f, 0.14f), new(0.09f, 0.2f, 0.15f), new(0.36f, 0.33f, 0.28f),
        new(0.2f, 0.09f, 0.06f)
    ];

    private static readonly Vector3[] RoofColors =
        [new(0.03f, 0.13f, 0.09f), new(0.28f, 0.15f, 0.03f), new(0.05f, 0.055f, 0.06f)];

    public static void AddShopHouse(BuildingMeshBuilder builder, in Building building)
    {
        var color = BuildingLook.Pick(WallColors, building);
        var roof = BuildingLook.Pick(RoofColors, building);
        var (width, depth, height) = (building.HalfWidth, building.HalfDepth, building.Height);
        builder.AddWalls(BuildingSurface.ShopHouseFacade, color);

        if (building.Clearance > 0f)
        {
            BuildingParts.AddArch(builder, building, Lacquer);
        }

        // A narrow roof above the shop, which also marks where the houses have different owners.
        AddEaves(builder, building, MathF.Max(ShopHeight, building.Clearance + 1.5f) + 0.1f, roof);

        if (building.Taper > 0.5f || BuildingLook.GetNumber(building) % 4 == 0)
        {
            builder.AddParapet(color, height);
            builder.AddRing(Gold, height + 0.5f, height + 0.7f, -0.08f, 0.1f);
        }
        else
        {
            builder.AddRoof(roof, height);
            BuildingRoofs.AddCurved(
                builder, new Vector3(0f, height, 0f), width + 0.02f, depth + 0.8f, depth * 0.55f, roof);
        }

        // Balconies in front of every second floor of some houses.
        for (var floor = ShopHeight + FloorHeight;
             BuildingLook.GetNumber(building) % 3 == 0 && building.Clearance == 0f && floor + FloorHeight < height;
             floor += 2f * FloorHeight)
        {
            builder.AddBox(
                new Vector3(0f, floor + 0.45f, depth + 0.45f), new Vector3(width * 0.8f, 0.5f, 0.45f), Lacquer);
            builder.AddBox(
                new Vector3(0f, floor + 0.98f, depth + 0.47f), new Vector3(width * 0.82f, 0.05f, 0.47f), Gold);
        }
    }

    /// <summary>Two beams, a sign between them and a roof with two smaller ones beside it.</summary>
    public static void AddGate(BuildingMeshBuilder builder, in Building building)
    {
        var (width, bottom, top) = (building.HalfWidth, building.Clearance, building.Height);
        var roof = RoofColors[0];
        AddBeam(bottom + 0.3f, 0.3f);
        AddBeam(top - 0.2f, 0.2f);

        // Short posts between both beams, the panel for the sign and the roofs.
        for (var i = 0; i < 4; i++)
        {
            builder.AddBox(
                new Vector3((width - 0.35f) * (2f * i / 3f - 1f), (bottom + top) / 2f, 0f),
                new Vector3(0.2f, (top - bottom) / 2f, 0.25f),
                Gold);
        }

        BuildingRoofs.AddCurved(builder, new Vector3(0f, top + 0.7f, 0f), width * 0.55f, 1.7f, 1.5f, roof);
        builder.AddBox(new Vector3(0f, top + 0.35f, 0f), new Vector3(width * 0.4f, 0.35f, 0.4f), Lacquer);

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            BuildingRoofs.AddCurved(
                builder, new Vector3(side * width * 0.72f, top, 0f), width * 0.4f, 1.4f, 1.1f, roof);
        }

        var sign = new BuildingSign(
            new Vector3(0f, (bottom + top) / 2f + 0.1f, 0f),
            new Vector3(width * 0.3f, 0.6f, 0.36f),
            new Vector3(1f, 0.32f, 0.06f))
        {
            HasOrnaments = true
        };
        builder.AddSign(sign);

        // Light along the lower edge shows the gate from far away.
        builder.AddBox(
            new Vector3(0f, bottom + 0.62f, 0f),
            new Vector3(width - 0.1f, 0.04f, 0.4f),
            new Vector3(1f, 0.35f, 0.06f),
            BuildingSurface.Glow);

        void AddBeam(float height, float halfHeight) => builder.AddBox(
            new Vector3(0f, height, 0f), new Vector3(width, halfHeight, 0.35f), Lacquer);
    }

    public static void AddGatePost(BuildingMeshBuilder builder, in Building building)
    {
        builder.AddWalls(BuildingSurface.Plain, Lacquer);
        builder.AddRoof(Lacquer, building.Height);
        builder.AddRing(Gold, building.Height - 0.8f, building.Height - 0.6f, -0.05f, 0.1f);
    }

    /// <summary>A rope that hangs down in the middle, with lanterns of paper.</summary>
    public static void AddLanterns(BuildingMeshBuilder builder, in Building building)
    {
        const int count = 6;
        const float sag = 0.8f;
        const float halfThickness = 0.02f;
        var (halfWidth, height) = (building.HalfWidth, building.Height);
        var previous = GetPoint(0);

        for (var i = 1; i <= count; i++)
        {
            var next = GetPoint(i);
            var up = Vector3.UnitY * halfThickness;
            builder.AddFlat(previous - up, next - up, next + up, previous + up, RopeColor);
            builder.AddFlat(next - up, previous - up, previous + up, next + up, RopeColor);

            if (i < count)
            {
                AddLantern(builder, next - 0.55f * Vector3.UnitY, 0.32f + (building.Seed >> i) % 3 * 0.05f);
            }

            previous = next;
        }

        Vector3 GetPoint(int index)
        {
            var along = 2f * index / count - 1f;

            return new Vector3(along * halfWidth, height - sag * (1f - along * along), 0f);
        }
    }

    /// <summary>A round body of paper between two caps.</summary>
    private static void AddLantern(BuildingMeshBuilder builder, Vector3 center, float radius)
    {
        const int sideCount = 8;
        ReadOnlySpan<(float Radius, float Height)> rings = [(0.45f, -0.8f), (1f, -0.35f), (1f, 0.35f), (0.45f, 0.8f)];

        for (var i = 0; i < sideCount; i++)
        {
            var (left, right) = (GetDirection(i), GetDirection(i + 1));

            for (var j = 0; j < rings.Length - 1; j++)
            {
                // The middle is brighter, because the lamp is there.
                builder.AddQuad(
                    GetPoint(left, rings[j]), GetPoint(right, rings[j]),
                    GetPoint(right, rings[j + 1]), GetPoint(left, rings[j + 1]),
                    PaperColor * (j == 1 ? 1f : 0.65f),
                    BuildingSurface.Paper);
            }
        }

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            builder.AddBox(
                center + new Vector3(0f, side * 0.84f * radius, 0f),
                new Vector3(0.36f * radius, 0.07f * radius, 0.36f * radius),
                Gold);
        }

        Vector3 GetPoint(Vector2 direction, (float Radius, float Height) ring) => center + radius * new Vector3(
            direction.X * ring.Radius, ring.Height, direction.Y * ring.Radius);

        static Vector2 GetDirection(int index)
        {
            var (sine, cosine) = MathF.SinCos(index * MathF.Tau / sideCount);
            return new Vector2(sine, cosine);
        }
    }

    /// <summary>A narrow tiled roof along the front.</summary>
    private static void AddEaves(BuildingMeshBuilder builder, in Building building, float height, Vector3 color)
    {
        const float reach = 0.9f;
        const float rise = 0.55f;
        var (width, wall) = (building.HalfWidth, building.HalfDepth);
        Vector3 left = new(-width, height, wall + reach);
        Vector3 right = new(width, height, wall + reach);
        Vector3 leftWall = new(-width, height, wall);
        Vector3 rightWall = new(width, height, wall);
        var up = Vector3.UnitY * rise;

        builder.AddQuad(left, right, rightWall + up, leftWall + up, color);
        builder.AddFlat(leftWall, rightWall, right, left, Lacquer);
        builder.AddTriangle(leftWall, left, leftWall + up, color);
        builder.AddTriangle(right, rightWall, rightWall + up, color);
    }
}
