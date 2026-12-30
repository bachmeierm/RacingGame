using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>
/// Creates the workshop of the player with everything in it. Its solid parts are in LandmarkLots. The front is +Z.
/// </summary>
internal static class WorkshopShape
{
    // How far things stand in front of a wall, so that no surfaces lie in each other.
    private const float Gap = 0.02f;

    private const float InnerHalfWidth = Workshop.HalfWidth - Workshop.WallThickness;
    private const float InnerHalfDepth = Workshop.HalfDepth - Workshop.WallThickness;

    private static readonly Vector3 FacadeColor = new(0.05f, 0.055f, 0.075f);
    private static readonly Vector3 WallColor = new(0.17f, 0.17f, 0.19f);
    private static readonly Vector3 BaseColor = new(0.035f, 0.035f, 0.045f);
    private static readonly Vector3 FloorColor = new(0.1f, 0.1f, 0.11f);
    private static readonly Vector3 SteelColor = new(0.28f, 0.29f, 0.31f);
    private static readonly Vector3 DarkSteelColor = new(0.05f, 0.05f, 0.055f);
    private static readonly Vector3 RubberColor = new(0.012f, 0.012f, 0.013f);
    private static readonly Vector3 CabinetColor = new(0.4f, 0.02f, 0.02f);
    private static readonly Vector3 WoodColor = new(0.2f, 0.12f, 0.06f);
    private static readonly Vector3 LineColor = new(0.55f, 0.4f, 0.03f);
    private static readonly Vector3 Pink = new(1f, 0.05f, 0.4f);
    private static readonly Vector3 Cyan = new(0.05f, 0.65f, 1f);
    private static readonly Vector3 TubeLight = new(0.8f, 0.9f, 1f);

    public static void Add(BuildingMeshBuilder builder, in Building building)
    {
        AddShell(builder, building.Foundation);
        AddFront(builder);
        AddFloor(builder);
        AddCeiling(builder);
        AddTools(builder);
        AddShelves(builder);
        AddTires(builder);
    }

    private static void AddShell(BuildingMeshBuilder builder, float foundation)
    {
        const float wall = Workshop.WallThickness / 2f;
        const float pier = (Workshop.HalfWidth - Workshop.GateHalfWidth) / 2f;
        const float ceiling = Workshop.CeilingHeight;

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            AddWall(new Vector3(side * (Workshop.HalfWidth - wall), 0f, 0f), wall, Workshop.HalfDepth);
            AddWall(new Vector3(side * (Workshop.HalfWidth - pier), 0f, Workshop.HalfDepth - wall), pier, wall);

            // A dark base and a band of light along the walls.
            builder.AddBox(
                new Vector3(side * (InnerHalfWidth - Gap), 0.6f, 0f),
                new Vector3(Gap, 0.6f, InnerHalfDepth), BaseColor);
            builder.AddBox(
                new Vector3(side * (InnerHalfWidth - 0.04f), 3.75f, 0f),
                new Vector3(0.03f, 0.03f, InnerHalfDepth - 0.3f),
                side < 0f ? Pink : Cyan,
                BuildingSurface.Glow);
        }

        AddWall(new Vector3(0f, 0f, wall - Workshop.HalfDepth), Workshop.HalfWidth, wall);
        builder.AddBox(
            new Vector3(0f, (Workshop.GateHeight + ceiling) / 2f, Workshop.HalfDepth - wall),
            new Vector3(Workshop.GateHalfWidth, (ceiling - Workshop.GateHeight) / 2f, wall),
            FacadeColor);

        // The roof with the wall around it.
        builder.AddBox(
            new Vector3(0f, (ceiling + Workshop.RoofHeight) / 2f, 0f),
            new Vector3(Workshop.HalfWidth, (Workshop.RoofHeight - ceiling) / 2f, Workshop.HalfDepth),
            FacadeColor);

        void AddWall(Vector3 place, float halfWidth, float halfDepth)
        {
            // Two layers, because the inside is brighter.
            builder.AddBox(
                place with { Y = (ceiling - foundation) / 2f },
                new Vector3(halfWidth, (ceiling + foundation) / 2f, halfDepth),
                FacadeColor);
            var inwards = new Vector3(-MathF.Sign(place.X), 0f, -MathF.Sign(place.Z));
            var isSide = halfWidth < halfDepth;
            var offset = isSide
                ? new Vector3(inwards.X * (halfWidth + Gap / 2f), 0f, 0f)
                : new Vector3(0f, 0f, inwards.Z * (halfDepth + Gap / 2f));
            builder.AddBox(
                (place + offset) with { Y = ceiling / 2f },
                isSide
                    ? new Vector3(Gap / 2f, ceiling / 2f, InnerHalfDepth)
                    : new Vector3(MathF.Min(halfWidth, InnerHalfWidth), ceiling / 2f, Gap / 2f),
                WallColor);
        }
    }

    /// <summary>A frame of light around the gate and the name on the roof.</summary>
    private static void AddFront(BuildingMeshBuilder builder)
    {
        const float front = Workshop.HalfDepth + 0.06f;
        const float frame = Workshop.GateHalfWidth + 0.18f;
        const float top = Workshop.GateHeight + 0.18f;

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            AddTube(new Vector3(side * frame, 0.2f, front), new Vector3(side * frame, top, front), Cyan);
            AddTube(new Vector3(side * 7.6f, 6.05f, front), new Vector3(side * 7.6f, 4.9f, front), Pink);

            // Lamps that light the driveway.
            builder.AddBox(
                new Vector3(side * 1.6f, 4.75f, front + 0.25f), new Vector3(0.3f, 0.08f, 0.22f), DarkSteelColor);
            builder.AddBox(
                new Vector3(side * 1.6f, 4.65f, front + 0.25f),
                new Vector3(0.24f, 0.02f, 0.16f),
                TubeLight,
                BuildingSurface.Glow);

            // The legs of the name.
            for (var x = 1.2f; x < 6f; x += 2f)
            {
                builder.AddBar(
                    new Vector3(side * x, Workshop.RoofHeight, Workshop.HalfDepth - 0.8f),
                    new Vector3(side * x, Workshop.RoofHeight + 2.6f, Workshop.HalfDepth - 0.8f),
                    0.05f,
                    DarkSteelColor);
            }
        }

        AddTube(new Vector3(-frame, top, front), new Vector3(frame, top, front), Cyan);
        AddTube(new Vector3(-7.6f, 6.05f, front), new Vector3(7.6f, 6.05f, front), Pink);
        AddName(builder, new Vector3(0f, Workshop.RoofHeight + 0.7f, Workshop.HalfDepth - 0.7f));

        void AddTube(Vector3 from, Vector3 to, Vector3 color) =>
            builder.AddBar(from, to, 0.035f, color, BuildingSurface.Glow);
    }

    /// <summary>Writes the name with tubes.</summary>
    private static void AddName(BuildingMeshBuilder builder, Vector3 bottom)
    {
        const float width = 1.25f;
        const float height = 1.75f;
        const float distance = 1.72f;
        const float slant = 0.22f;

        // The corners of each letter as columns from 0 to 2 and rows from 0 at the bottom to 4.
        ReadOnlySpan<string> letters = ["23 14 04 00 20 22 12", "00 03 14 23 20 22 02", "00 04 24 22 02 12 20"];
        ReadOnlySpan<int> word = [0, 1, 2, 1, 0, 3];
        const string lastLetter = "24 04 00 20 00 02 12";

        for (var i = 0; i < word.Length; i++)
        {
            var corners = (word[i] == 3 ? lastLetter : letters[word[i]]).Split(' ');
            var left = (i - word.Length / 2f) * distance + (distance - width) / 2f;

            for (var j = 1; j < corners.Length; j++)
            {
                builder.AddBar(GetPoint(corners[j - 1]), GetPoint(corners[j]), 0.05f, Pink, BuildingSurface.Glow);
            }

            Vector3 GetPoint(string corner)
            {
                var (x, y) = ((corner[0] - '0') / 2f * width, (corner[1] - '0') / 4f * height);
                return bottom + new Vector3(left + x + y * slant, y, 0f);
            }
        }

        builder.AddBar(
            bottom + new Vector3(-5.2f, -0.3f, 0f), bottom + new Vector3(5.2f, -0.3f, 0f), 0.04f, Cyan,
            BuildingSurface.Glow);
    }

    private static void AddFloor(BuildingMeshBuilder builder)
    {
        const float height = Workshop.FloorHeight;
        const int ringParts = 40;
        const float ringRadius = 3.1f;

        builder.AddBox(
            new Vector3(0f, height / 2f - 0.5f, 0f),
            new Vector3(InnerHalfWidth, height / 2f + 0.5f, InnerHalfDepth),
            FloorColor);

        const float apron = (Workshop.WallThickness + Workshop.ApronLength) / 2f;
        builder.AddBox(
            new Vector3(0f, height / 2f - 0.5f, InnerHalfDepth + apron),
            new Vector3(Workshop.GateHalfWidth, height / 2f + 0.5f, apron),
            FloorColor);

        // Lines lead to the place of the car.
        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            builder.AddBox(
                new Vector3(side * 1.6f, height, 5.9f), new Vector3(0.05f, 0.004f, 2.4f), LineColor);
        }

        // A ring of light around the car.
        for (var i = 0; i < ringParts; i++)
        {
            builder.AddBar(
                GetPoint(i), GetPoint(i + 1), 0.015f, i % 2 == 0 ? Cyan : Pink, BuildingSurface.Glow);
        }

        static Vector3 GetPoint(int index)
        {
            var (sine, cosine) = MathF.SinCos(index * MathF.Tau / ringParts);
            return new Vector3(sine * ringRadius, height, cosine * ringRadius);
        }
    }

    private static void AddCeiling(BuildingMeshBuilder builder)
    {
        const float height = Workshop.CeilingHeight;

        for (var z = -6f; z <= 6f; z += 3f)
        {
            builder.AddBox(
                new Vector3(0f, height - 0.14f, z), new Vector3(InnerHalfWidth, 0.14f, 0.1f), DarkSteelColor);
        }

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            for (var z = -4.5f; z <= 4.5f; z += 3f)
            {
                builder.AddBox(
                    new Vector3(side * 2.6f, height - 0.32f, z), new Vector3(0.14f, 0.05f, 1.2f), SteelColor);
                builder.AddBox(
                    new Vector3(side * 2.6f, height - 0.38f, z),
                    new Vector3(0.05f, 0.02f, 1.1f),
                    TubeLight,
                    BuildingSurface.Glow);
            }
        }

        // The drum that the gate rolls onto.
        builder.AddCylinder(
            new Vector3(-Workshop.GateHalfWidth - 0.2f, Workshop.GateHeight + 0.45f, InnerHalfDepth - 0.4f),
            new Vector3(Workshop.GateHalfWidth + 0.2f, Workshop.GateHeight + 0.45f, InnerHalfDepth - 0.4f),
            0.32f,
            SteelColor);
    }

    /// <summary>A bench with a cabinet below a board full of tools, along the left wall.</summary>
    private static void AddTools(BuildingMeshBuilder builder)
    {
        const float wall = -InnerHalfWidth;

        builder.AddBox(new Vector3(wall + 0.45f, 0.95f, -1f), new Vector3(0.42f, 0.05f, 2.6f), WoodColor);

        foreach (var z in (ReadOnlySpan<float>)[-3.4f, 1.4f])
        {
            builder.AddBox(new Vector3(wall + 0.45f, 0.48f, z), new Vector3(0.36f, 0.42f, 0.06f), SteelColor);
        }

        builder.AddBox(new Vector3(wall + 0.08f, 2.2f, -1f), new Vector3(0.04f, 0.85f, 2.5f), BaseColor * 1.6f);

        for (var i = 0; i < 16; i++)
        {
            // Wrenches from small to large, then hammers and saws.
            var z = -3.2f + i * 0.29f;
            var length = i < 9 ? 0.16f + i * 0.035f : 0.3f;
            var y = 2.75f - length;
            builder.AddBox(new Vector3(wall + 0.14f, y, z), new Vector3(0.015f, length, 0.022f), SteelColor);
            builder.AddBox(
                new Vector3(wall + 0.14f, i < 9 ? y + length : y - length, z),
                new Vector3(0.025f, 0.05f, i < 9 ? 0.05f : 0.09f),
                i < 9 ? SteelColor * 1.3f : i % 2 == 0 ? CabinetColor : WoodColor);
        }

        // A red cabinet with drawers.
        builder.AddBox(new Vector3(wall + 0.42f, 0.75f, 3.1f), new Vector3(0.36f, 0.62f, 0.7f), CabinetColor);

        for (var i = 0; i < 5; i++)
        {
            builder.AddBox(
                new Vector3(wall + 0.79f, 0.32f + i * 0.21f, 3.1f), new Vector3(0.015f, 0.015f, 0.55f), SteelColor);
        }

        // A vice, a radio and cans on the bench.
        builder.AddBox(new Vector3(wall + 0.6f, 1.12f, -3f), new Vector3(0.12f, 0.12f, 0.08f), SteelColor);
        builder.AddBox(new Vector3(wall + 0.4f, 1.16f, 0.6f), new Vector3(0.1f, 0.15f, 0.28f), DarkSteelColor);
        builder.AddBox(
            new Vector3(wall + 0.51f, 1.2f, 0.6f), new Vector3(0.01f, 0.03f, 0.2f), Cyan, BuildingSurface.Glow);

        for (var i = 0; i < 4; i++)
        {
            var place = new Vector3(wall + 0.3f + i % 2 * 0.18f, 1f, -1.6f + i * 0.17f);
            builder.AddCylinder(
                place, place + new Vector3(0f, 0.2f, 0f), 0.06f, i % 2 == 0 ? CabinetColor : SteelColor);
        }
    }

    /// <summary>Shelves with rims along the right wall and an ornament of light at the back.</summary>
    private static void AddShelves(BuildingMeshBuilder builder)
    {
        const float wall = InnerHalfWidth;

        foreach (var height in (ReadOnlySpan<float>)[0.4f, 1.35f, 2.3f])
        {
            builder.AddBox(new Vector3(wall - 0.4f, height, -1f), new Vector3(0.36f, 0.03f, 3f), SteelColor);

            for (var i = 0; i < 7; i++)
            {
                var place = new Vector3(wall - 0.55f, height + 0.38f, -3.6f + i * 0.86f);
                builder.AddCylinder(
                    place, place + new Vector3(0.24f, 0f, 0f), 0.34f, i % 3 == 1 ? RubberColor : SteelColor * 1.3f);
                builder.AddCylinder(
                    place - new Vector3(0.02f, 0f, 0f), place, 0.22f, i % 3 == 1 ? SteelColor * 1.3f : DarkSteelColor);
            }
        }

        foreach (var z in (ReadOnlySpan<float>)[-4.05f, -1f, 2.05f])
        {
            builder.AddBox(new Vector3(wall - 0.4f, 1.6f, z), new Vector3(0.36f, 1.6f, 0.03f), DarkSteelColor);
        }

        builder.AddSign(new BuildingSign(
            new Vector3(0f, 2.9f, -InnerHalfDepth + 0.1f), new Vector3(2.4f, 0.55f, 0.06f), Pink)
        {
            HasOrnaments = true
        });

        // An engine on a stand in the corner.
        var engine = new Vector3(4.6f, 0.9f, -6.6f);
        builder.AddBox(engine, new Vector3(0.35f, 0.28f, 0.45f), SteelColor);
        builder.AddBox(engine + new Vector3(0f, 0.34f, 0f), new Vector3(0.22f, 0.08f, 0.42f), CabinetColor);
        builder.AddBar(engine - new Vector3(0f, 0.8f, 0f), engine, 0.08f, DarkSteelColor);
        builder.AddBox(engine - new Vector3(0f, 0.78f, 0f), new Vector3(0.5f, 0.05f, 0.5f), DarkSteelColor);
    }

    /// <summary>Stacks of tires inside and beside the gate, and barrels.</summary>
    private static void AddTires(BuildingMeshBuilder builder)
    {
        AddStack(new Vector3(-6.6f, Workshop.FloorHeight, -6.9f), 5);
        AddStack(new Vector3(-5.7f, Workshop.FloorHeight, -7.3f), 3);
        AddStack(new Vector3(-4.7f, 0f, Workshop.HalfDepth + 0.45f), 4);
        AddStack(new Vector3(-5.55f, 0f, Workshop.HalfDepth + 0.45f), 5);
        AddStack(new Vector3(-6.4f, 0f, Workshop.HalfDepth + 0.45f), 2);

        for (var i = 0; i < 2; i++)
        {
            var place = new Vector3(4.9f + i * 0.75f, 0f, Workshop.HalfDepth + 0.42f);
            builder.AddCylinder(
                place, place + new Vector3(0f, 0.9f, 0f), 0.3f,
                i == 0 ? CabinetColor : new Vector3(0.03f, 0.12f, 0.3f));
        }

        void AddStack(Vector3 place, int count)
        {
            for (var i = 0; i < count; i++)
            {
                // Nobody stacks tires exactly.
                var bottom = place + new Vector3(MathF.Sin(i * 2.3f) * 0.04f, i * 0.23f, MathF.Cos(i * 3.1f) * 0.03f);
                builder.AddCylinder(bottom, bottom + new Vector3(0f, 0.21f, 0f), 0.36f, RubberColor);
                builder.AddCylinder(
                    bottom + new Vector3(0f, 0.21f, 0f), bottom + new Vector3(0f, 0.215f, 0f), 0.2f, BaseColor * 0.2f);
            }
        }
    }
}
