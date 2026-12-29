using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Creates the landmarks that are towers.</summary>
internal static class TowerShapes
{
    private static readonly Vector3 GlassColor = new(0.035f, 0.045f, 0.07f);
    private static readonly Vector3 Pink = new(1f, 0.05f, 0.4f);
    private static readonly Vector3 Cyan = new(0.05f, 0.65f, 1f);
    private static readonly Vector3 BrickColor = new(0.24f, 0.075f, 0.045f);
    private static readonly Vector3 StoneColor = new(0.42f, 0.39f, 0.33f);
    private static readonly Vector3 CopperColor = new(0.05f, 0.13f, 0.1f);
    private static readonly Vector3 DialColor = new(0.55f, 0.45f, 0.28f);
    private static readonly Vector3 DarkMetal = new(0.02f, 0.02f, 0.022f);
    private static readonly Vector3 Lacquer = new(0.32f, 0.02f, 0.015f);
    private static readonly Vector3 PagodaRoof = new(0.03f, 0.13f, 0.09f);
    private static readonly Vector3 LampColor = new(0.5f, 0.24f, 0.07f);
    private static readonly Vector3 GoldLight = new(1f, 0.4f, 0.06f);

    // The four directions to which the sides of a square tower look.
    private static readonly Vector3[] Sides = [Vector3.UnitZ, Vector3.UnitX, -Vector3.UnitZ, -Vector3.UnitX];

    /// <summary>Three steps of glass with tubes along all edges, signs and a mast.</summary>
    public static void AddNeonTower(BuildingMeshBuilder builder, in Building building)
    {
        const float mastHeight = 34f;
        ReadOnlySpan<(float Top, float Inset)> steps =
            [(0.5f * building.Height, 0f), (0.82f * building.Height, 3.5f), (building.Height, 7f)];
        var bottom = -building.Foundation;

        foreach (var (top, inset) in steps)
        {
            var color = inset == 3.5f ? Cyan : Pink;
            var half = building.HalfWidth - inset;
            builder.AddWalls(BuildingSurface.TowerFacade, GlassColor, bottom, top, inset);
            builder.AddParapet(GlassColor, top, inset);
            builder.AddRing(color, top - 0.4f, top + 0.2f, inset - 0.3f, 0.35f, BuildingSurface.Glow);

            foreach (var x in (ReadOnlySpan<float>)[-1f, 1f])
            {
                foreach (var z in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    var foot = new Vector3(x * half, MathF.Max(bottom, 5f), z * half);
                    builder.AddBar(foot, foot with { Y = top }, 0.16f, color, BuildingSurface.Glow);
                }
            }

            bottom = top;
        }

        // A crown of light whose tubes meet at the mast.
        var peak = new Vector3(0f, building.Height + mastHeight, 0f);
        var crown = building.HalfWidth - 7f;
        builder.AddBar(new Vector3(0f, building.Height, 0f), peak, 0.35f, DarkMetal);
        builder.AddBox(peak, new Vector3(0.6f, 0.6f, 0.6f), new Vector3(1f, 0.04f, 0.02f), BuildingSurface.Glow);

        foreach (var x in (ReadOnlySpan<float>)[-1f, 1f])
        {
            foreach (var z in (ReadOnlySpan<float>)[-1f, 1f])
            {
                builder.AddBar(
                    new Vector3(x * crown, building.Height, z * crown),
                    peak - 12f * Vector3.UnitY,
                    0.12f,
                    Cyan,
                    BuildingSurface.Glow);
            }
        }

        // Signs that can be read from the streets around the square.
        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            builder.AddSign(new BuildingSign(
                new Vector3(side * 9f, 34f, building.HalfDepth + 1.4f), new Vector3(0.25f, 14f, 1.3f), Pink));
            builder.AddSign(new BuildingSign(
                new Vector3(side * 9f, 34f, -building.HalfDepth - 1.4f), new Vector3(0.25f, 14f, 1.3f), Cyan));
            builder.AddSign(new BuildingSign(
                new Vector3(side * (building.HalfWidth + 0.3f), 8f, 0f), new Vector3(0.25f, 1.6f, 9f), Pink));
        }
    }

    /// <summary>A brick tower with a clock on every side, an open floor for the bells and a copper roof.</summary>
    public static void AddBellTower(BuildingMeshBuilder builder, in Building building)
    {
        const float belfryHeight = 6f;
        const float spireHeight = 15f;
        var (half, top) = (building.HalfWidth, building.Height);
        builder.AddWalls(BuildingSurface.CollegeFacade, BrickColor);
        builder.AddRing(StoneColor, top - 9.6f, top - 9f, -0.3f, 0.3f);
        builder.AddRing(StoneColor, top - 0.6f, top, -0.5f, 0.5f);
        builder.AddRoof(StoneColor, top);

        foreach (var side in Sides)
        {
            AddClock(builder, side * (half + 0.12f) + new Vector3(0f, top - 4.8f, 0f), side);
        }

        // The columns of the belfry with warm light between them.
        for (var i = 0; i < 12; i++)
        {
            var side = Sides[i / 3];
            var along = new Vector3(side.Z, 0f, -side.X);
            BuildingParts.AddColumn(
                builder, side * (half - 0.5f) + along * ((i % 3 - 1) * (half - 0.5f)), top, top + belfryHeight, 0.35f,
                StoneColor);
        }

        builder.AddBox(
            new Vector3(0f, top + belfryHeight / 2f, 0f),
            new Vector3(1.4f, belfryHeight / 2f, 1.4f),
            LampColor,
            BuildingSurface.Paper);

        var roof = new Vector3(0f, top + belfryHeight + 0.3f, 0f);
        builder.AddBox(roof, new Vector3(half + 0.5f, 0.3f, half + 0.5f), StoneColor);
        builder.AddSpire(roof + 0.3f * Vector3.UnitY, half + 0.2f, spireHeight, CopperColor);
        builder.AddBox(
            roof + (spireHeight + 0.6f) * Vector3.UnitY,
            new Vector3(0.3f, 0.5f, 0.3f),
            GoldLight,
            BuildingSurface.Glow);
    }

    /// <summary>Floors that get smaller, each below a roof with light along its edge.</summary>
    public static void AddPagoda(BuildingMeshBuilder builder, in Building building)
    {
        const int floorCount = 7;
        const float inset = 0.65f;
        const float reach = 2.1f;
        const float ledge = 0.9f;
        var floorHeight = building.Height / floorCount;

        for (var i = 0; i < floorCount; i++)
        {
            var bottom = i * floorHeight;
            var top = bottom + floorHeight;
            var half = building.HalfWidth - i * inset;
            builder.AddWalls(
                BuildingSurface.Plain, Lacquer, i == 0 ? -building.Foundation : bottom, top, i * inset);

            foreach (var side in Sides)
            {
                AddPagodaWindows(builder, side, half, bottom, floorHeight);
            }

            // The next floor stands on this roof, the last one ends in a point.
            var isLast = i == floorCount - 1;
            BuildingRoofs.AddSkirt(
                builder,
                new Vector3(0f, top - ledge, 0f),
                isLast ? 0.2f : half - inset,
                half + reach,
                isLast ? 4.5f : ledge + 0.6f,
                PagodaRoof);
            builder.AddRing(
                GoldLight,
                top - ledge - 0.14f,
                top - ledge - 0.04f,
                i * inset - reach + 0.25f,
                0.1f,
                BuildingSurface.Glow);
        }

        // The rings on the needle.
        var needle = building.Height + 3f;
        builder.AddBar(
            new Vector3(0f, needle, 0f), new Vector3(0f, needle + 8f, 0f), 0.12f, GoldLight, BuildingSurface.Glow);

        for (var i = 0; i < 4; i++)
        {
            builder.AddBox(
                new Vector3(0f, needle + 2f + i * 1.3f, 0f),
                new Vector3(0.8f - i * 0.15f, 0.12f, 0.8f - i * 0.15f),
                StoneColor);
        }
    }

    private static void AddPagodaWindows(
        BuildingMeshBuilder builder, Vector3 side, float half, float bottom, float floorHeight)
    {
        const int count = 3;
        var along = new Vector3(side.Z, 0f, -side.X);
        var width = 2f * half / count;

        for (var i = 0; i < count; i++)
        {
            var center = side * (half + 0.02f) + along * ((i - (count - 1) / 2f) * width) +
                         Vector3.UnitY * (bottom + floorHeight * 0.45f);
            var size = Vector3.Abs(along) * (width * 0.32f) + Vector3.Abs(side) * 0.04f +
                       Vector3.UnitY * (floorHeight * 0.24f);
            builder.AddBox(center, size, LampColor, BuildingSurface.Paper);
        }
    }

    /// <summary>A round dial that shines, with two hands.</summary>
    private static void AddClock(BuildingMeshBuilder builder, Vector3 center, Vector3 side)
    {
        const int sideCount = 16;
        const float radius = 2.3f;
        var along = new Vector3(side.Z, 0f, -side.X);

        for (var i = 0; i < sideCount; i++)
        {
            builder.AddTriangle(
                center, GetPoint(i, radius), GetPoint(i + 1, radius), DialColor, BuildingSurface.Paper);
            builder.AddBar(GetPoint(i, radius + 0.1f), GetPoint(i + 1, radius + 0.1f), 0.16f, StoneColor);
        }

        // Always shortly before midnight, when the races begin.
        AddHand(angle: 0.18f, length: 1.2f, halfThickness: 0.1f);
        AddHand(angle: 0.55f, length: 1.9f, halfThickness: 0.07f);

        // Counterclockwise when seen from the front.
        Vector3 GetPoint(float index, float distance)
        {
            var (sine, cosine) = MathF.SinCos(index * MathF.Tau / sideCount);
            return center + along * (cosine * distance) + Vector3.UnitY * (sine * distance);
        }

        void AddHand(float angle, float length, float halfThickness)
        {
            var (sine, cosine) = MathF.SinCos(angle);
            var start = center + side * 0.12f;
            builder.AddBar(
                start, start + (Vector3.UnitY * cosine - along * sine) * length, halfThickness, DarkMetal);
        }
    }
}
