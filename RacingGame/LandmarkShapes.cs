using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Creates the landmarks that are not towers. Their solid parts are in LandmarkLots.</summary>
internal static class LandmarkShapes
{
    private static readonly Vector3 StoneColor = new(0.4f, 0.35f, 0.27f);
    private static readonly Vector3 SlateColor = new(0.045f, 0.05f, 0.06f);
    private static readonly Vector3 CopperColor = new(0.05f, 0.13f, 0.1f);
    private static readonly Vector3 WindowColor = new(0.5f, 0.24f, 0.07f);
    private static readonly Vector3 SteelColor = new(0.3f, 0.31f, 0.33f);
    private static readonly Vector3 CraneColor = new(0.4f, 0.06f, 0.03f);
    private static readonly Vector3 PlasterColor = new(0.6f, 0.58f, 0.54f);
    private static readonly Vector3 RockColor = new(0.13f, 0.11f, 0.09f);
    private static readonly Vector3 Pink = new(1f, 0.05f, 0.4f);
    private static readonly Vector3 Cyan = new(0.05f, 0.65f, 1f);
    private static readonly Vector3 WarningColor = new(1f, 0.04f, 0.02f);
    private static readonly Vector3 WarmLight = new(1f, 0.55f, 0.2f);

    /// <summary>A long nave with a transept, a dome above their crossing and two towers at the front.</summary>
    public static void AddCathedral(BuildingMeshBuilder builder, in Building building)
    {
        const float roofRise = 9f;
        const float crossing = -9f;
        var (width, depth, height) = (building.HalfWidth, building.HalfDepth, building.Height);
        var foundation = building.Foundation;
        builder.AddWalls(BuildingSurface.Plain, StoneColor);
        AddRoof(new Vector3(0f, height, 0f), new Vector3(width, roofRise, depth));

        // The transept, whose ridge runs across.
        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            AddBlock(new Vector3(side * 16f, 0f, crossing), 5f, 8f, height);
            Vector3 front = new(side * 21f, height, crossing + 8f);
            Vector3 back = new(side * 21f, height, crossing - 8f);
            Vector3 peak = new(side * 21f, height + 7f, crossing);
            var inner = new Vector3(side * -21f, 0f, 0f);

            if (side > 0f)
            {
                builder.AddTriangle(front, back, peak, StoneColor);
                builder.AddFlat(front + inner, front, peak, peak + inner, SlateColor);
                builder.AddFlat(back, back + inner, peak + inner, peak, SlateColor);
            }
            else
            {
                builder.AddTriangle(back, front, peak, StoneColor);
                builder.AddFlat(front, front + inner, peak + inner, peak, SlateColor);
                builder.AddFlat(back + inner, back, peak, peak + inner, SlateColor);
            }

            AddTower(new Vector3(side * 16f, 0f, 21f));
        }

        // High windows between pillars along the nave.
        for (var z = -22f; z < 15f; z += 5.4f)
        {
            if (MathF.Abs(z - crossing) < 10f)
            {
                continue;
            }

            foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
            {
                AddWindow(new Vector3(side * width, 11f, z), new Vector3(0.05f, 5.5f, 0.9f));
                builder.AddBox(
                    new Vector3(side * (width + 0.4f), height / 2f + 2f, z + 2.7f),
                    new Vector3(0.5f, height / 2f - 2f, 0.5f),
                    StoneColor * 0.85f);
            }
        }

        // The portal with the round window above it.
        AddWindow(new Vector3(0f, 3.4f, depth), new Vector3(2.2f, 3.4f, 0.05f));
        AddRoundWindow(new Vector3(0f, 14.5f, depth + 0.1f), radius: 4f);
        AddDome(new Vector3(0f, height + roofRise - 3f, crossing), radius: 8f);

        void AddRoof(Vector3 center, Vector3 size)
        {
            Vector3 left = center + new Vector3(-size.X, 0f, size.Z);
            Vector3 right = center + new Vector3(size.X, 0f, size.Z);
            var peak = center + new Vector3(0f, size.Y, size.Z);
            var back = new Vector3(0f, 0f, -2f * size.Z);
            builder.AddTriangle(left, right, peak, StoneColor);
            builder.AddTriangle(right + back, left + back, peak + back, StoneColor);
            builder.AddFlat(right, right + back, peak + back, peak, SlateColor);
            builder.AddFlat(left + back, left, peak, peak + back, SlateColor);
        }

        void AddBlock(Vector3 foot, float halfWidth, float halfDepth, float top) => builder.AddBox(
            foot + Vector3.UnitY * ((top - foundation) / 2f),
            new Vector3(halfWidth, (top + foundation) / 2f, halfDepth),
            StoneColor);

        void AddTower(Vector3 foot)
        {
            const float half = 5f;
            const float top = 44f;
            AddBlock(foot, half, half, top);

            foreach (var ledge in (ReadOnlySpan<float>)[16f, 30f, top])
            {
                builder.AddBox(
                    foot + Vector3.UnitY * ledge, new Vector3(half + 0.35f, 0.35f, half + 0.35f), StoneColor);
            }

            // Openings for the bells on every side.
            AddWindow(foot + new Vector3(0f, 37f, 0f), new Vector3(half + 0.05f, 4f, 1.1f));
            AddWindow(foot + new Vector3(0f, 37f, 0f), new Vector3(1.1f, 4f, half + 0.05f));
            AddWindow(foot + new Vector3(0f, 22.5f, 0f), new Vector3(0.7f, 3f, half + 0.05f));
            builder.AddSpire(foot + Vector3.UnitY * (top + 0.35f), half - 0.4f, 17f, CopperColor);
        }

        void AddWindow(Vector3 center, Vector3 halfSize) =>
            builder.AddBox(center, halfSize, WindowColor, BuildingSurface.Paper);

        void AddRoundWindow(Vector3 center, float radius)
        {
            const int petalCount = 12;

            for (var i = 0; i < petalCount; i++)
            {
                var (from, to) = (GetPoint(i + 0.08f), GetPoint(i + 0.92f));
                var color = i % 2 == 0 ? new Vector3(0.45f, 0.08f, 0.1f) : new Vector3(0.12f, 0.16f, 0.45f);
                builder.AddTriangle(center, from, to, color, BuildingSurface.Paper);
                builder.AddBar(GetPoint(i), GetPoint(i + 1), 0.22f, StoneColor);
            }

            Vector3 GetPoint(float index)
            {
                var (sine, cosine) = MathF.SinCos(index * MathF.Tau / petalCount);
                return center + new Vector3(cosine, sine, 0f) * radius;
            }
        }

        void AddDome(Vector3 center, float radius)
        {
            const int sideCount = 12;
            const float drumHeight = 6f;
            ReadOnlySpan<(float Radius, float Height)> rings =
            [
                (1f, 0f), (1f, drumHeight / radius), (0.96f, drumHeight / radius + 0.3f),
                (0.74f, drumHeight / radius + 0.72f), (0.38f, drumHeight / radius + 1f),
                (0.14f, drumHeight / radius + 1.08f)
            ];

            for (var i = 0; i < sideCount; i++)
            {
                for (var j = 0; j < rings.Length - 1; j++)
                {
                    builder.AddFlat(
                        GetPoint(i, rings[j]), GetPoint(i + 1, rings[j]), GetPoint(i + 1, rings[j + 1]),
                        GetPoint(i, rings[j + 1]), j == 0 ? StoneColor : CopperColor);
                }

                var (left, right) = (GetPoint(i + 0.3f, (1.01f, 0.2f)), GetPoint(i + 0.7f, (1.01f, 0.2f)));
                var up = Vector3.UnitY * (drumHeight * 0.55f);
                builder.AddQuad(left, right, right + up, left + up, WindowColor, BuildingSurface.Paper);
            }

            // The lantern on top.
            var top = center + Vector3.UnitY * (radius * 1.08f + drumHeight);
            builder.AddBox(
                top + Vector3.UnitY, new Vector3(0.9f, 1.2f, 0.9f), WarmLight * 0.6f, BuildingSurface.Paper);
            builder.AddSpire(top + 2.2f * Vector3.UnitY, 1.3f, 4f, CopperColor);

            Vector3 GetPoint(float index, (float Radius, float Height) ring)
            {
                var (sine, cosine) = MathF.SinCos(index * MathF.Tau / sideCount);
                return center + radius * new Vector3(sine * ring.Radius, ring.Height, cosine * ring.Radius);
            }
        }
    }

    /// <summary>Two rings of light with cabins between them, on two pairs of legs.</summary>
    public static void AddFerrisWheel(BuildingMeshBuilder builder, in Building building)
    {
        const float radius = 30f;
        const float hubHeight = 35f;
        const float ringDistance = 1.8f;
        const int segmentCount = 36;
        const int cabinCount = 18;
        var hub = new Vector3(0f, hubHeight, 0f);
        builder.AddWalls(BuildingSurface.Plain, SteelColor);
        builder.AddRoof(SteelColor * 0.6f, building.Height);
        builder.AddBar(hub - 3.2f * Vector3.UnitZ, hub + 3.2f * Vector3.UnitZ, 0.9f, SteelColor);

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            var offset = Vector3.UnitZ * (side * ringDistance);

            for (var i = 0; i < segmentCount; i++)
            {
                var (from, to) = (GetPoint(i, segmentCount), GetPoint(i + 1, segmentCount));
                var color = i / 3 % 2 == 0 ? Pink : Cyan;
                builder.AddBar(from + offset, to + offset, 0.2f, color, BuildingSurface.Glow);

                if (i % 2 == 0)
                {
                    builder.AddBar(hub + offset, from + offset, 0.09f, SteelColor);

                    // Bulbs along the spokes.
                    for (var share = 0.3f; share < 0.95f; share += 0.2f)
                    {
                        builder.AddBox(
                            Vector3.Lerp(hub, from, share) + offset * 1.1f,
                            new Vector3(0.16f),
                            color,
                            BuildingSurface.Glow);
                    }
                }
            }

            foreach (var foot in (ReadOnlySpan<float>)[-14f, 14f])
            {
                builder.AddBar(
                    new Vector3(foot, -building.Foundation, side * 6f),
                    hub + new Vector3(0f, 0f, side * 3f),
                    0.55f,
                    PlasterColor);
            }
        }

        for (var i = 0; i < cabinCount; i++)
        {
            // The cabins hang below the ring.
            var center = GetPoint(i, cabinCount) - 1.9f * Vector3.UnitY;
            var color = i % 3 == 0 ? Pink : i % 3 == 1 ? Cyan : WarmLight;
            builder.AddBox(center, new Vector3(1.1f, 0.5f, 1.2f), color * 0.3f);
            builder.AddBox(
                center + 0.85f * Vector3.UnitY,
                new Vector3(1.05f, 0.4f, 1.15f),
                WarmLight * 0.35f,
                BuildingSurface.Paper);
            builder.AddBox(center + 1.4f * Vector3.UnitY, new Vector3(1.2f, 0.14f, 1.3f), color * 0.3f);
        }

        Vector3 GetPoint(int index, int count)
        {
            var (sine, cosine) = MathF.SinCos(index * MathF.Tau / count);
            return hub + new Vector3(sine, cosine, 0f) * radius;
        }
    }

    /// <summary>A crane on four legs with a long arm to both sides, which carries a container.</summary>
    public static void AddGantryCrane(BuildingMeshBuilder builder, in Building building)
    {
        const float frontReach = 52f;
        const float backReach = 26f;
        const float peakHeight = 62f;
        const float width = 9f;
        const float depth = 14f;
        var (bottom, top) = (building.Clearance, building.Height);

        foreach (var x in (ReadOnlySpan<float>)[-1f, 1f])
        {
            foreach (var z in (ReadOnlySpan<float>)[-1f, 1f])
            {
                builder.AddBox(
                    new Vector3(x * width, (bottom - 3f) / 2f, z * depth),
                    new Vector3(0.9f, (bottom + 3f) / 2f, 1.5f),
                    CraneColor);
                builder.AddBar(
                    new Vector3(x * width, bottom, z * depth), new Vector3(x * 2.4f, peakHeight, 0f), 0.4f, CraneColor);
            }

            // The arm consists of two girders with struts between their edges.
            var side = x * 2.4f;
            AddGirder(side, bottom + 1f);
            AddGirder(side, top);
            builder.AddBar(
                new Vector3(side, peakHeight, 0f), new Vector3(side, top, frontReach * 0.85f), 0.16f, SteelColor);
            builder.AddBar(
                new Vector3(side, peakHeight, 0f), new Vector3(side, top, frontReach * 0.45f), 0.16f, SteelColor);
            builder.AddBar(
                new Vector3(side, peakHeight, 0f), new Vector3(side, top, -backReach * 0.9f), 0.16f, SteelColor);

            for (var z = -backReach; z < frontReach - 1f; z += 6f)
            {
                builder.AddBar(
                    new Vector3(side, bottom + 1f, z), new Vector3(side, top, z + 3f), 0.14f, CraneColor);
                builder.AddBar(
                    new Vector3(side, top, z + 3f), new Vector3(side, bottom + 1f, z + 6f), 0.14f, CraneColor);
            }

            foreach (var z in (ReadOnlySpan<float>)[-depth, depth])
            {
                builder.AddBox(
                    new Vector3(0f, bottom - 1f, z), new Vector3(width + 0.9f, 1f, 1f), CraneColor);
            }

            foreach (var light in (ReadOnlySpan<Vector3>)
                     [
                         new(side, top + 0.7f, frontReach), new(side, peakHeight + 0.5f, 0f),
                         new(side, top + 0.7f, -backReach)
                     ])
            {
                builder.AddBox(light, new Vector3(0.4f), WarningColor, BuildingSurface.Glow);
            }
        }

        // The house for the machines, and the cabin below the arm with its load.
        builder.AddBox(new Vector3(0f, top + 2.6f, -14f), new Vector3(4f, 2.4f, 6f), PlasterColor * 0.6f);
        builder.AddBox(new Vector3(0f, bottom - 1.2f, 30f), new Vector3(1.6f, 1.4f, 2f), PlasterColor * 0.6f);
        builder.AddBox(
            new Vector3(0f, bottom - 1.1f, 31.2f),
            new Vector3(1.65f, 0.7f, 0.9f),
            WarmLight * 0.5f,
            BuildingSurface.Paper);
        builder.AddBox(
            new Vector3(0f, 19f, 36f),
            new Vector3(1.22f, 1.3f, 6.1f),
            new Vector3(0.03f, 0.1f, 0.25f),
            BuildingSurface.Container);

        foreach (var x in (ReadOnlySpan<float>)[-1f, 1f])
        {
            builder.AddBar(new Vector3(x, 20f, 36f), new Vector3(x, bottom, 36f), 0.05f, SteelColor);
        }

        void AddGirder(float x, float height) => builder.AddBox(
            new Vector3(x, height, (frontReach - backReach) / 2f),
            new Vector3(0.35f, 0.4f, (frontReach + backReach) / 2f),
            CraneColor);
    }

    /// <summary>White floors that lie across each other, on a plateau of rock with a pool.</summary>
    public static void AddMansion(BuildingMeshBuilder builder, in Building building)
    {
        var (width, depth, ground) = (building.HalfWidth, building.HalfDepth, building.Height);
        builder.AddWalls(BuildingSurface.Plain, RockColor);
        builder.AddRoof(PlasterColor * 0.5f, ground);
        builder.AddRing(PlasterColor * 0.6f, ground - 0.5f, ground + 0.15f, -0.25f, 0.6f);

        AddFloor(new Vector3(-4f, ground, -7f), new Vector3(17f, 4.2f, 7f));
        AddFloor(new Vector3(4f, ground + 4.6f, -6f), new Vector3(14f, 3.8f, 8.5f));
        AddFloor(new Vector3(-7f, ground + 8.8f, -8f), new Vector3(8f, 3.6f, 5f));

        // The upper floors stand on pillars where nothing is below them.
        foreach (var x in (ReadOnlySpan<float>)[15f, 17f])
        {
            builder.AddBox(new Vector3(x, ground + 2.3f, 1.5f), new Vector3(0.25f, 2.3f, 0.25f), PlasterColor);
        }

        // The pool in front of the house shines.
        builder.AddBox(
            new Vector3(3f, ground + 0.05f, depth - 6f),
            new Vector3(9f, 0.08f, 3f),
            new Vector3(0.02f, 0.28f, 0.34f),
            BuildingSurface.Paper);
        builder.AddBox(
            new Vector3(3f, ground + 0.02f, depth - 6f), new Vector3(9.5f, 0.09f, 3.5f), PlasterColor);

        // Lamps along the edge of the plateau.
        for (var x = -width + 2f; x < width; x += 5.5f)
        {
            builder.AddBox(
                new Vector3(x, ground + 0.5f, depth - 0.6f),
                new Vector3(0.12f, 0.35f, 0.12f),
                WarmLight,
                BuildingSurface.Glow);
        }

        void AddFloor(Vector3 foot, Vector3 size)
        {
            const float overhang = 1.2f;
            const float slab = 0.3f;
            var wall = foot + Vector3.UnitY * (size.Y / 2f);
            builder.AddBox(wall, size with { Y = size.Y / 2f }, PlasterColor * 0.8f);

            // Glass from the floor to the ceiling at the front.
            for (var x = -size.X + 1.6f; x < size.X - 1f; x += 3.1f)
            {
                builder.AddBox(
                    foot + new Vector3(x, size.Y / 2f, size.Z),
                    new Vector3(1.4f, size.Y / 2f - 0.5f, 0.06f),
                    WarmLight * 0.42f,
                    BuildingSurface.Paper);
            }

            var roof = foot + Vector3.UnitY * (size.Y + slab / 2f);
            builder.AddBox(
                roof, new Vector3(size.X + overhang, slab / 2f, size.Z + overhang), PlasterColor);
            builder.AddBox(
                roof + new Vector3(0f, 0f, size.Z + overhang),
                new Vector3(size.X + overhang, 0.05f, 0.05f),
                WarmLight,
                BuildingSurface.Glow);
        }
    }
}
