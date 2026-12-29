using System.Numerics;

namespace RacingGame.Cars;

/// <summary>Calculates the cabin of a car: roof, pillars, windows and what is visible behind them.</summary>
internal static class CarCabinShape
{
    private const float SectionDistance = 0.07f;
    private const int SideSteps = 6;
    private const int EdgeSteps = 4;
    private const float Crown = 0.035f;
    private const float RoofEdgeRadius = 0.07f;

    // The pillar behind the doors, and the end of the side windows behind the roof.
    private const float PillarWidth = 0.06f;
    private const float WindowEnd = 0.3f;

    private const float SeatOffset = 0.36f;

    private static readonly float[] TopShares = [0.75f, 0.5f, 0.25f, 0f];

    private static int PointCount => 2 + SideSteps + EdgeSteps + TopShares.Length;

    public static void Add(CarShapeBuilder builder, CarDesign design)
    {
        AddShell(builder, design);
        AddInterior(builder, design);
    }

    private static void AddShell(CarShapeBuilder builder, CarDesign design)
    {
        var sections = GetSections(design);
        var skin = new CarSkin(sections.Length, PointCount);

        for (var i = 0; i < sections.Length; i++)
        {
            WriteSection(design, sections[i], skin, i);
        }

        skin.AddTo(
            builder,
            (section, step) =>
            {
                var z = (sections[section] + sections[section + 1]) / 2f;
                var isTop = step >= 1 + SideSteps + EdgeSteps;
                var isSide = step is > 1 and < 1 + SideSteps;
                var isPillar = MathF.Abs(z - design.Pillar) < PillarWidth / 2f || z > design.RoofEnd + WindowEnd;

                return isTop && (z < design.RoofStart || z > design.RoofEnd) || (isSide && !isPillar)
                    ? CarMaterial.Glass
                    : step <= 1 || (isSide && z < design.RoofEnd) ? CarMaterial.Plastic : CarMaterial.Painted;
            },
            CarMaterial.Interior);
    }

    private static float[] GetSections(CarDesign design)
    {
        var (start, end) = (design.Roof.Start, design.Roof.End);
        var count = (int)((end - start) / SectionDistance);
        var sections = new List<float>();

        for (var i = 0; i <= count; i++)
        {
            sections.Add(float.Lerp(start, end, i / (float)count));
        }

        // The materials change exactly here.
        sections.AddRange(
        [
            design.RoofStart, design.RoofEnd, design.RoofEnd + WindowEnd,
            design.Pillar - PillarWidth / 2f, design.Pillar + PillarWidth / 2f
        ]);
        sections.Sort();

        return [.. sections];
    }

    private static void WriteSection(CarDesign design, float z, CarSkin skin, int section)
    {
        // Slightly inside of the body, so that no gap is visible.
        var sill = GetSill(design, z);
        var top = MathF.Max(design.Roof.Get(z), sill + 0.01f);
        var edge = top - MathF.Min(Crown, (top - sill) / 3f);
        var radius = MathF.Min(RoofEdgeRadius, (edge - sill) / 2f);
        var shoulder = edge - radius;
        var fullHeight = design.Roof.Maximum - sill;

        skin[section, 0] = new Vector3(design.SillWidth, sill, z);

        for (var i = 0; i <= SideSteps; i++)
        {
            var y = float.Lerp(sill, shoulder, i / (float)SideSteps);
            skin[section, 1 + i] = new Vector3(
                float.Lerp(design.SillWidth, design.RoofWidth, (y - sill) / fullHeight), y, z);
        }

        skin.WriteTop(section, 1 + SideSteps, edge, top, RoofEdgeRadius, EdgeSteps, TopShares);
    }

    private static float GetSill(CarDesign design, float z) => design.Top.Get(z) - Crown - 0.02f;

    /// <summary>
    /// Adds what is above the sills. The floor is hidden, so everything begins at the height of the hood.
    /// </summary>
    private static void AddInterior(CarShapeBuilder builder, CarDesign design)
    {
        var seat = design.RoofStart + 0.5f;
        var sill = GetSill(design, seat);
        var roof = design.Roof.Get(seat);
        var height = roof - sill;

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            AddSeat(builder, new Vector3(side * SeatOffset, sill, seat), height);
        }

        if (design.HasRearSeats)
        {
            builder.AddBox(
                new Vector3(0f, sill + 0.05f, seat + 0.75f),
                new Vector3(0.6f, 0.1f, 0.06f),
                Quaternion.Identity,
                CarMaterial.Seat);
        }

        // The dashboard below the windshield with its shining displays.
        var dashboard = design.RoofStart - 0.18f;
        var dashboardSill = GetSill(design, dashboard);
        builder.AddBox(
            new Vector3(0f, dashboardSill + 0.01f, dashboard - 0.1f),
            new Vector3(design.SillWidth - 0.08f, 0.035f, 0.14f),
            Quaternion.Identity,
            CarMaterial.Interior);
        builder.AddBox(
            new Vector3(-SeatOffset, dashboardSill + 0.05f, dashboard + 0.045f),
            new Vector3(0.11f, 0.022f, 0.004f),
            Quaternion.Identity,
            CarMaterial.Display);
        builder.AddBox(
            new Vector3(0f, dashboardSill + 0.045f, dashboard + 0.045f),
            new Vector3(0.09f, 0.018f, 0.004f),
            Quaternion.Identity,
            CarMaterial.Display);
        AddDriver(builder, new Vector3(-SeatOffset, sill, seat - 0.1f), height, dashboard + 0.14f);
    }

    private static void AddSeat(CarShapeBuilder builder, Vector3 foot, float height)
    {
        var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.2f);
        builder.AddBox(
            foot + new Vector3(0f, height * 0.18f, 0.04f),
            new Vector3(0.21f, height * 0.28f, 0.05f),
            lean,
            CarMaterial.Seat);
        builder.AddBox(
            foot + new Vector3(0f, height * 0.6f, 0.1f),
            new Vector3(0.12f, height * 0.12f, 0.04f),
            lean,
            CarMaterial.Seat);
    }

    private static void AddDriver(CarShapeBuilder builder, Vector3 foot, float height, float wheel)
    {
        builder.AddEllipsoid(
            foot + new Vector3(0f, height * 0.6f, 0f), new Vector3(0.085f, 0.115f, 0.1f), CarMaterial.Driver);
        builder.AddEllipsoid(
            foot + new Vector3(0f, height * 0.14f, 0f), new Vector3(0.21f, 0.13f, 0.11f), CarMaterial.Seat);
        builder.AddRing(
            new Vector3(foot.X, foot.Y + 0.05f, wheel),
            Quaternion.CreateFromAxisAngle(Vector3.UnitX, -0.4f),
            radius: 0.17f,
            thickness: 0.014f,
            CarMaterial.Plastic);
    }
}
