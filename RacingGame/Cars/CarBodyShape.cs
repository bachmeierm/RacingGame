using System.Numerics;

namespace RacingGame.Cars;

/// <summary>
/// Calculates the body of a car. Its skin spans cross sections along the car, each a line from the bottom over the
/// side to the middle of the top. Lamps and other details are boxes that stick out of it.
/// </summary>
internal static class CarBodyShape
{
    private const float SectionDistance = 0.07f;
    private const int SectionsPerArch = 14;

    // The parts of a cross section.
    private const int SideSteps = 6;
    private const int EdgeSteps = 4;
    private const int TopSteps = 4;
    private const int SectionPointCount = 1 + SideSteps + EdgeSteps + TopSteps + 1;

    private const float Bottom = -0.3f;
    private const float EdgeRadius = 0.11f;
    private const float RoofEdgeRadius = 0.07f;

    // How much the middle of hood and roof is higher than their sides, and how much the sides bulge.
    private const float Crown = 0.035f;
    private const float Bulge = 0.05f;

    // The pillar behind the doors, and the end of the side windows.
    private const float PillarWidth = 0.07f;

    // Two sections at the same place let the body end abruptly at the wheels.
    private const float Gap = 0.001f;

    private static readonly Quaternion Straight = Quaternion.Identity;

    public static CarShape Create(CarDesign design)
    {
        var builder = new CarShapeBuilder();
        AddLowerBody(builder, design);
        AddCabin(builder, design);
        AddDetails(builder, design);

        return builder.Build();
    }

    /// <summary>One lamp of the light bar. It glows like a headlamp.</summary>
    /// <param name="design">The car below it.</param>
    /// <param name="side">-1 for the left lamp and 1 for the right one.</param>
    public static CarShape CreateBeacon(CarDesign design, float side)
    {
        var builder = new CarShapeBuilder();
        var center = GetLightBarCenter(design);
        builder.AddBox(
            center with { X = side * 0.3f }, new Vector3(0.22f, 0.055f, 0.09f), Straight, CarMaterial.Headlamp);

        return builder.Build();
    }

    private static Vector3 GetLightBarCenter(CarDesign design) =>
        new(0f, design.Roof.Maximum + 0.04f, design.RoofStart + 0.4f);

    private static void AddLowerBody(CarShapeBuilder builder, CarDesign design)
    {
        var sections = GetSections(design);
        var skin = new Vector3[sections.Length, SectionPointCount];

        for (var i = 0; i < sections.Length; i++)
        {
            WriteBodySection(design, sections[i], skin, i);
        }

        // The first strip closes the bottom towards the wheels.
        AddSkin(builder, skin, (_, step) => step switch
        {
            0 => CarMaterial.Shadow,
            1 => CarMaterial.Plastic,
            _ => CarMaterial.Painted
        });
        AddEnd(builder, skin, section: 0, -Vector3.UnitZ);
        AddEnd(builder, skin, sections.Length - 1, Vector3.UnitZ);

        // Hides that the body is hollow. Low enough to stay below a flat hood.
        builder.AddBox(
            new Vector3(0f, -0.12f, 0f),
            new Vector3(0.62f, 0.18f, design.AxleDistance + design.ArchRadius + 0.02f),
            Straight,
            CarMaterial.Shadow);
    }

    /// <returns>The places of the cross sections, closer together above the wheels.</returns>
    private static float[] GetSections(CarDesign design)
    {
        var halfLength = design.BodySize.Z / 2f;
        var sections = new List<float>();

        for (var i = 0; i <= (int)(2f * halfLength / SectionDistance); i++)
        {
            sections.Add(-halfLength + i * 2f * halfLength / (int)(2f * halfLength / SectionDistance));
        }

        foreach (var axle in (ReadOnlySpan<float>)[-design.AxleDistance, design.AxleDistance])
        {
            sections.RemoveAll(z => MathF.Abs(z - axle) < design.ArchRadius + SectionDistance / 3f);
            sections.Add(axle - design.ArchRadius - Gap);
            sections.Add(axle + design.ArchRadius + Gap);

            for (var i = 0; i <= SectionsPerArch; i++)
            {
                sections.Add(axle - design.ArchRadius * MathF.Cos(MathF.PI * i / SectionsPerArch));
            }
        }

        sections.Sort();
        return [.. sections];
    }

    private static void WriteBodySection(CarDesign design, float z, Vector3[,] skin, int section)
    {
        var top = design.Top.Get(z);
        var edge = top - Crown;
        var shoulder = edge - EdgeRadius;
        var (bottom, flare) = GetArch(design, z);
        var width = design.Side.Get(z) + flare;

        // Low noses would turn the side upside down.
        shoulder = MathF.Max(shoulder, bottom + 0.02f);

        skin[section, 0] = new Vector3(0.6f, bottom, z);

        for (var i = 0; i <= SideSteps; i++)
        {
            var y = float.Lerp(bottom, shoulder, i / (float)SideSteps);

            // The widest place is between the bottom and the shoulder.
            var height = (y - Bottom) / (shoulder - Bottom);
            var x = width - Bulge * (2f * height - 1.1f) * (2f * height - 1.1f);
            skin[section, 1 + i] = new Vector3(x, y, z);
        }

        WriteTop(skin, section, 1 + SideSteps, edge, top, EdgeRadius);
    }

    /// <summary>Continues a cross section from the last point of its side to the middle of the car.</summary>
    /// <param name="skin">The cross sections.</param>
    /// <param name="section">The cross section.</param>
    /// <param name="last">The last point of the side.</param>
    /// <param name="edge">The height of the outer end of the top.</param>
    /// <param name="top">The height of its middle.</param>
    /// <param name="radius">The width of the rounded edge.</param>
    private static void WriteTop(Vector3[,] skin, int section, int last, float edge, float top, float radius)
    {
        var start = skin[section, last];
        var inner = start.X - radius;

        for (var i = 1; i <= EdgeSteps; i++)
        {
            var (sine, cosine) = MathF.SinCos(MathF.PI / 2f * i / EdgeSteps);
            skin[section, last + i] = new Vector3(
                inner + radius * cosine, start.Y + (edge - start.Y) * sine, start.Z);
        }

        for (var i = 1; i <= TopSteps; i++)
        {
            var share = 1f - i / (float)TopSteps;
            skin[section, last + EdgeSteps + i] = new Vector3(
                inner * share, top - (top - edge) * share * share, start.Z);
        }
    }

    /// <returns>The lower end of the side, and how far it sticks out.</returns>
    private static (float Bottom, float Flare) GetArch(CarDesign design, float z)
    {
        var offset = MathF.Abs(MathF.Abs(z) - design.AxleDistance);
        var reach = design.ArchRadius * 1.6f;
        var share = MathF.Max(1f - offset / reach, 0f);
        var flare = design.FlareWidth * share * share * (3f - 2f * share);

        if (offset > design.ArchRadius)
        {
            return (Bottom, flare);
        }

        var height = design.AxleHeight +
                     MathF.Sqrt(MathF.Max(design.ArchRadius * design.ArchRadius - offset * offset, 0f));

        return (MathF.Max(height, Bottom), flare);
    }

    private static void AddCabin(CarShapeBuilder builder, CarDesign design)
    {
        var sections = GetCabinSections(design);
        var skin = new Vector3[sections.Length, SectionPointCount];

        for (var i = 0; i < sections.Length; i++)
        {
            WriteCabinSection(design, sections[i], skin, i);
        }

        AddSkin(builder, skin, (section, step) =>
        {
            var z = (sections[section] + sections[section + 1]) / 2f;
            var isTop = step >= 1 + SideSteps + EdgeSteps;
            var isSide = step is > 1 and < 1 + SideSteps;
            var isPillar = MathF.Abs(z - GetPillar(design)) < PillarWidth / 2f || z > design.RoofEnd + 0.3f;

            return isTop && (z < design.RoofStart || z > design.RoofEnd) || (isSide && !isPillar)
                ? CarMaterial.Glass
                : CarMaterial.Painted;
        });
    }

    private static float GetPillar(CarDesign design) => float.Lerp(design.RoofStart, design.RoofEnd, 0.6f);

    private static float[] GetCabinSections(CarDesign design)
    {
        var (start, end) = (design.Roof.Start, design.Roof.End);
        var count = (int)((end - start) / SectionDistance);
        var sections = new List<float>();

        for (var i = 0; i <= count; i++)
        {
            sections.Add(float.Lerp(start, end, i / (float)count));
        }

        // The colors change exactly here.
        var pillar = GetPillar(design);
        sections.AddRange(
        [
            design.RoofStart, design.RoofEnd, design.RoofEnd + 0.3f,
            pillar - PillarWidth / 2f, pillar + PillarWidth / 2f
        ]);
        sections.Sort();

        return [.. sections];
    }

    private static void WriteCabinSection(CarDesign design, float z, Vector3[,] skin, int section)
    {
        // Slightly inside of the body, so that no gap is visible.
        var sill = design.Top.Get(z) - Crown - 0.02f;
        var top = MathF.Max(design.Roof.Get(z), sill + 0.01f);
        var edge = top - MathF.Min(Crown, (top - sill) / 3f);
        var radius = MathF.Min(RoofEdgeRadius, (edge - sill) / 2f);
        var shoulder = edge - radius;
        var fullHeight = design.Roof.Maximum - sill;

        skin[section, 0] = new Vector3(design.SillWidth, sill, z);

        for (var i = 0; i <= SideSteps; i++)
        {
            var y = float.Lerp(sill, shoulder, i / (float)SideSteps);
            var x = float.Lerp(design.SillWidth, design.RoofWidth, (y - sill) / fullHeight);
            skin[section, 1 + i] = new Vector3(x, y, z);
        }

        WriteTop(skin, section, 1 + SideSteps, edge, top, RoofEdgeRadius);
    }

    /// <summary>Adds the sides between all neighboring points, on the left and the right.</summary>
    /// <param name="builder">Receives them.</param>
    /// <param name="skin">The points by cross section and step.</param>
    /// <param name="getMaterial">The material between a section and a step and their next ones.</param>
    private static void AddSkin(CarShapeBuilder builder, Vector3[,] skin, Func<int, int, CarMaterial> getMaterial)
    {
        for (var section = 0; section < skin.GetLength(0) - 1; section++)
        {
            for (var step = 0; step < SectionPointCount - 1; step++)
            {
                builder.AddMirroredQuad(
                    GetPoint(skin, section, step),
                    GetPoint(skin, section, step + 1),
                    GetPoint(skin, section + 1, step + 1),
                    GetPoint(skin, section + 1, step),
                    getMaterial(section, step));
            }
        }
    }

    /// <summary>Closes the skin at the front or the back.</summary>
    private static void AddEnd(CarShapeBuilder builder, Vector3[,] skin, int section, Vector3 normal)
    {
        for (var step = 1; step < SectionPointCount - 1; step++)
        {
            var (lower, upper) = (skin[section, step], skin[section, step + 1]);
            builder.AddMirroredQuad(
                new SurfacePoint(lower, normal),
                new SurfacePoint(lower with { X = 0f }, normal),
                new SurfacePoint(upper with { X = 0f }, normal),
                new SurfacePoint(upper, normal),
                step == 1 ? CarMaterial.Plastic : CarMaterial.Painted);
        }
    }

    /// <returns>A point with the direction that is perpendicular to the lines through its neighbors.</returns>
    private static SurfacePoint GetPoint(Vector3[,] skin, int section, int step)
    {
        var lastSection = skin.GetLength(0) - 1;

        // The bottom has its own direction, everything else is smooth.
        var firstStep = step == 0 ? 0 : 1;
        var along = skin[Math.Min(section + 1, lastSection), step] - skin[Math.Max(section - 1, 0), step];
        var across = step == SectionPointCount - 1
            ? new Vector3(-1f, 0f, 0f)
            : skin[section, step + 1] - skin[section, Math.Max(step - 1, firstStep)];
        var normal = Vector3.Cross(across, along);

        return new SurfacePoint(
            skin[section, step],
            step == 0 || normal.LengthSquared() < 1e-12f ? -Vector3.UnitY : Vector3.Normalize(normal));
    }

    private static void AddDetails(CarShapeBuilder builder, CarDesign design)
    {
        var halfLength = design.BodySize.Z / 2f;
        var (noseTop, tailTop) = (design.Top.Get(-halfLength), design.Top.Get(halfLength));
        var (noseWidth, tailWidth) = (design.Side.Get(-halfLength), design.Side.Get(halfLength));

        // The front: air intake, splitter and lamps that follow the corners.
        builder.AddBox(
            new Vector3(0f, noseTop - 0.27f, -halfLength),
            new Vector3(0.42f, 0.065f, 0.012f),
            Straight,
            CarMaterial.Shadow);
        builder.AddMirroredBox(
            new Vector3(noseWidth - 0.15f, noseTop - 0.27f, -halfLength),
            new Vector3(0.09f, 0.05f, 0.012f),
            yaw: 0f,
            CarMaterial.Shadow);
        builder.AddBox(
            new Vector3(0f, Bottom, -halfLength + 0.08f),
            new Vector3(noseWidth, 0.012f, 0.13f),
            Straight,
            CarMaterial.Plastic);
        builder.AddMirroredBox(
            new Vector3(noseWidth - 0.13f, noseTop - 0.1f, -halfLength + 0.03f),
            new Vector3(0.17f, 0.032f, 0.05f),
            yaw: -0.3f,
            CarMaterial.Headlamp);

        // The back: lamps, bumper and exhaust pipes.
        AddTaillamps(builder, design, tailTop, tailWidth, halfLength);
        builder.AddBox(
            new Vector3(0f, Bottom + 0.08f, halfLength),
            new Vector3(0.68f, 0.09f, 0.02f),
            Straight,
            CarMaterial.Plastic);
        builder.AddMirroredBox(
            new Vector3(0.5f, -design.BodySize.Y / 2f + 0.1f, halfLength + 0.02f),
            new Vector3(0.06f, 0.035f, 0.05f),
            yaw: 0f,
            CarMaterial.Metal);

        // Mirrors and door sills.
        builder.AddMirroredBox(
            new Vector3(0.93f, design.Top.Get(design.RoofStart - 0.35f) + 0.06f, design.RoofStart - 0.35f),
            new Vector3(0.09f, 0.045f, 0.05f),
            yaw: 0.15f,
            CarMaterial.Painted);
        builder.AddMirroredBox(
            new Vector3(design.Side.Get(0f) - 0.03f, Bottom, 0f),
            new Vector3(0.06f, 0.02f, design.AxleDistance - design.ArchRadius - 0.03f),
            yaw: 0f,
            CarMaterial.Plastic);

        if (design.HasLightBar)
        {
            builder.AddBox(
                GetLightBarCenter(design), new Vector3(0.08f, 0.05f, 0.1f), Straight, CarMaterial.Plastic);
        }

        if (design.WingHeight > 0f)
        {
            AddWing(builder, design, tailTop, halfLength);
        }
    }

    private static void AddTaillamps(
        CarShapeBuilder builder, CarDesign design, float top, float width, float halfLength)
    {
        if (design.HasTaillampBar)
        {
            builder.AddBox(
                new Vector3(0f, top - 0.13f, halfLength),
                new Vector3(width - 0.06f, 0.018f, 0.015f),
                Straight,
                CarMaterial.Taillamp);
            return;
        }

        builder.AddBox(
            new Vector3(0f, top - 0.15f, halfLength),
            new Vector3(width - 0.05f, 0.06f, 0.008f),
            Straight,
            CarMaterial.Plastic);

        foreach (var x in (ReadOnlySpan<float>)[0.24f, 0.46f])
        {
            builder.AddMirroredBox(
                new Vector3(width - x + 0.08f, top - 0.15f, halfLength + 0.004f),
                new Vector3(0.085f, 0.036f, 0.015f),
                yaw: 0f,
                CarMaterial.Taillamp);
        }
    }

    private static void AddWing(CarShapeBuilder builder, CarDesign design, float tailTop, float halfLength)
    {
        var center = new Vector3(0f, tailTop + design.WingHeight, halfLength - 0.12f);
        var tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.12f);

        builder.AddBox(center, new Vector3(0.78f, 0.014f, 0.15f), tilt, CarMaterial.Plastic);
        builder.AddMirroredBox(
            center + new Vector3(0.78f, -0.03f, 0f), new Vector3(0.01f, 0.05f, 0.15f), yaw: 0f, CarMaterial.Painted);
        builder.AddMirroredBox(
            center + new Vector3(0.45f, -design.WingHeight / 2f, 0f),
            new Vector3(0.012f, design.WingHeight / 2f, 0.07f),
            yaw: 0f,
            CarMaterial.Plastic);
    }
}
