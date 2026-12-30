using System.Numerics;

namespace RacingGame.Cars;

/// <summary>
/// Calculates the body of a car. Its skin spans cross sections along the car, each a line from the bottom over the
/// side to the middle of the top. Lamps and other details are added to it.
/// </summary>
internal static class CarBodyShape
{
    /// <summary>The height of the lower edge of the skin.</summary>
    public const float Bottom = -0.3f;

    // How much the middle of the hood is higher than its sides.
    private const float Crown = 0.035f;
    private const float EdgeRadius = 0.1f;

    private const float SectionDistance = 0.07f;
    private const int SectionsPerArch = 16;
    private const int EdgeSteps = 4;

    // The gaps between the panels.
    private const float GapWidth = 0.009f;
    private const int SillGapStep = 3;
    private const float HoodFrontDistance = 0.24f;
    private const float TrunkEndDistance = 0.06f;

    // Two sections at the same place let the body end abruptly at the wheels.
    private const float ArchGap = 0.001f;

    // Close to both ends, the skin follows the shape of the bumpers.
    private const float BumperDepth = 0.28f;

    // Just above the box that hides the hollow body.
    private const float BayFloor = 0.062f;

    // The distance of the inner walls behind the wheels to the middle of the car.
    private const float WheelHouseDepth = 0.6f;

    // The heights of the points on the side. The narrow step near the bottom is the gap below the door.
    private static readonly float[] SideShares =
        [0f, 0.08f, 0.15f, 0.166f, 0.3f, 0.44f, 0.56f, 0.64f, 0.68f, 0.73f, 0.85f, 1f];

    // How far the side is inside of its widest line, by height: a tucked sill, a hollow and a sharp line above it.
    private static readonly Curve SideInset = new(
        (0f, 0.05f), (0.12f, 0.022f), (0.35f, 0.018f), (0.56f, 0.032f), (0.68f, 0f), (0.8f, 0.006f), (1f, 0.03f));

    // The narrow step is the gap beside hood and trunk.
    private static readonly float[] TopShares = [0.9f, 0.888f, 0.6f, 0.3f, 0f];

    // The first strip of the top that belongs to the hood, behind the gap.
    private static int HoodStep => TopStep + 2;

    // The strip between the rounded edge and the top.
    private static int TopStep => SidePointCount + EdgeSteps;

    private static int SidePointCount => SideShares.Length;

    private static int SectionPointCount => 1 + SidePointCount + EdgeSteps + TopShares.Length;

    /// <summary>The whole car.</summary>
    public static CarShape Create(CarDesign design) => Create(design, hasHood: true);

    /// <summary>The car with an open engine bay, for a hood that is drawn on its own.</summary>
    public static CarShape CreateWithoutHood(CarDesign design) => Create(design, hasHood: false);

    /// <summary>The hood of the same car, in its closed position.</summary>
    /// <param name="design">The car.</param>
    /// <param name="material">What it is made of.</param>
    /// <param name="addDetails">Adds what is on it, or null for a smooth one.</param>
    public static CarShape CreateHood(
        CarDesign design, CarMaterial material, Action<CarShapeBuilder, CarDesign>? addDetails = null)
    {
        var builder = new CarShapeBuilder();
        var sections = GetSections(design);
        CreateSkin(design, sections).AddTo(
            builder,
            (_, _) => material,
            lining: CarMaterial.Plastic,
            isIncluded: (section, step) => IsHood(design, sections, section, step));
        addDetails?.Invoke(builder, design);

        return builder.Build();
    }

    /// <returns>The line around which the hood turns: height and place along the car.</returns>
    public static Vector3 GetHinge(CarDesign design) => new(0f, design.Top.Get(design.Roof.Start), design.Roof.Start);

    /// <returns>The height of the closed hood.</returns>
    public static float GetHoodHeight(CarDesign design, float x, float z)
    {
        var share = x / (design.Side.Get(z) - EdgeRadius);
        return design.Top.Get(z) - Crown * share * share;
    }

    private static CarShape Create(CarDesign design, bool hasHood)
    {
        var builder = new CarShapeBuilder();
        AddLowerBody(builder, design, hasHood);
        CarCabinShape.Add(builder, design);
        CarFrontShape.Add(builder, design);
        CarRearShape.Add(builder, design);
        AddDetails(builder, design);

        return builder.Build();
    }

    /// <summary>One lamp of the light bar. It glows like a headlamp.</summary>
    /// <param name="design">The car below it.</param>
    /// <param name="side">-1 for the left lamp and 1 for the right one.</param>
    public static CarShape CreateBeacon(CarDesign design, float side)
    {
        var builder = new CarShapeBuilder();
        builder.AddBox(
            GetLightBarCenter(design) with { X = side * 0.3f },
            new Vector3(0.22f, 0.055f, 0.09f),
            Quaternion.Identity,
            CarMaterial.Headlamp);

        return builder.Build();
    }

    private static Vector3 GetLightBarCenter(CarDesign design) =>
        new(0f, design.Roof.Maximum + 0.04f, design.RoofStart + 0.4f);

    private static CarSkin CreateSkin(CarDesign design, float[] sections)
    {
        var skin = new CarSkin(sections.Length, SectionPointCount);
        var (front, back) = (CarEnd.CreateFront(design), CarEnd.CreateBack(design));

        for (var i = 0; i < sections.Length; i++)
        {
            WriteSection(design, sections[i], skin, i);
            BendEnd(sections[i] < 0f ? front : back, design, sections[i], skin, i);
        }

        return skin;
    }

    /// <returns>Whether the side between a section and a step and their next ones can be opened.</returns>
    private static bool IsHood(CarDesign design, float[] sections, int section, int step)
    {
        var start = -design.BodySize.Z / 2f + HoodFrontDistance + GapWidth;

        return step >= HoodStep &&
               sections[section] > start - 1e-4f &&
               GetMiddle(sections, section) < design.Roof.Start;
    }

    private static float GetMiddle(float[] sections, int section) => (sections[section] + sections[section + 1]) / 2f;

    private static void AddLowerBody(CarShapeBuilder builder, CarDesign design, bool hasHood)
    {
        var sections = GetSections(design);
        var skin = CreateSkin(design, sections);
        var (front, back) = (CarEnd.CreateFront(design), CarEnd.CreateBack(design));

        skin.AddTo(
            builder,
            (section, step) => GetMaterial(
                design, GetMiddle(sections, section), sections[section + 1] - sections[section], step),
            isIncluded: (section, step) => hasHood || !IsHood(design, sections, section, step));

        if (!hasHood)
        {
            AddEngineBay(builder, design, sections, skin);
        }

        front.AddSurface(
            builder, skin.GetOuterPoints(0), step => step <= 1 ? CarMaterial.Plastic : CarMaterial.Painted);
        back.AddSurface(
            builder,
            skin.GetOuterPoints(sections.Length - 1),
            step => step <= 3 ? CarMaterial.Plastic : CarMaterial.Painted);
        AddWheelHouses(builder, design);

        // Hides that the body is hollow. Low enough to stay below a flat hood.
        builder.AddBox(
            new Vector3(0f, -0.12f, 0f),
            new Vector3(0.62f, 0.18f, design.AxleDistance + design.ArchRadius + 0.02f),
            Quaternion.Identity,
            CarMaterial.Shadow);
    }

    /// <summary>Adds the walls and the floor that are visible below an open hood.</summary>
    private static void AddEngineBay(CarShapeBuilder builder, CarDesign design, float[] sections, CarSkin skin)
    {
        var (first, last) = (0, sections.Length - 1);

        while (!IsHood(design, sections, first, HoodStep))
        {
            first++;
        }

        while (!IsHood(design, sections, last - 1, HoodStep))
        {
            last--;
        }

        for (var i = first; i < last; i++)
        {
            var (start, end) = (skin[i, HoodStep], skin[i + 1, HoodStep]);
            AddWall(start, end, -Vector3.UnitX);
            builder.AddMirroredQuad(
                GetFloor(start),
                GetFloor(end),
                GetFloor(end with { X = 0f }),
                GetFloor(start with { X = 0f }),
                CarMaterial.Shadow);
        }

        for (var step = HoodStep; step < SectionPointCount - 1; step++)
        {
            AddWall(skin[first, step], skin[first, step + 1], Vector3.UnitZ);
            AddWall(skin[last, step], skin[last, step + 1], -Vector3.UnitZ);
        }

        void AddWall(Vector3 start, Vector3 end, Vector3 normal) => builder.AddMirroredQuad(
            new SurfacePoint(start, normal),
            new SurfacePoint(end, normal),
            new SurfacePoint(end with { Y = BayFloor }, normal),
            new SurfacePoint(start with { Y = BayFloor }, normal),
            CarMaterial.Interior);

        static SurfacePoint GetFloor(Vector3 point) => new(point with { Y = BayFloor }, Vector3.UnitY);
    }

    private static CarMaterial GetMaterial(CarDesign design, float z, float length, int step)
    {
        var halfLength = design.BodySize.Z / 2f;
        var isAcrossGap = length < GapWidth * 1.01f && length > GapWidth * 0.99f;
        var isDoor = z > design.DoorStart && z < design.DoorEnd + GapWidth;
        var isHood = z > -halfLength + HoodFrontDistance && z < design.Roof.Start;
        var isTrunk = z > design.Roof.End && z < halfLength - TrunkEndDistance;

        if (step >= TopStep)
        {
            // The cabin has its own roof, and the floor below it belongs to the interior.
            var isCabin = z > design.Roof.Start + 0.06f && z < design.Roof.End - 0.06f;
            var isPanelGap = (isHood || isTrunk) && (step == TopStep + 1 || (isAcrossGap && step > TopStep));

            return isCabin ? CarMaterial.Interior : isPanelGap ? CarMaterial.Shadow : CarMaterial.Painted;
        }

        // The first strip closes the bottom towards the wheels.
        return step == 0 ? CarMaterial.Shadow
            : step <= 1 ? CarMaterial.Plastic
            : isDoor && step >= SillGapStep && (isAcrossGap || step == SillGapStep) ? CarMaterial.Shadow
            : CarMaterial.Painted;
    }

    /// <returns>The places of the cross sections, closer together above the wheels and at the gaps.</returns>
    private static float[] GetSections(CarDesign design)
    {
        var halfLength = design.BodySize.Z / 2f;
        var count = (int)(2f * halfLength / SectionDistance);
        var sections = new List<float>();

        for (var i = 0; i <= count; i++)
        {
            sections.Add(-halfLength + i * 2f * halfLength / count);
        }

        foreach (var axle in (ReadOnlySpan<float>)[-design.AxleDistance, design.AxleDistance])
        {
            sections.RemoveAll(z => MathF.Abs(z - axle) < design.ArchRadius + SectionDistance / 3f);
            sections.Add(axle - design.ArchRadius - ArchGap);
            sections.Add(axle + design.ArchRadius + ArchGap);

            for (var i = 0; i <= SectionsPerArch; i++)
            {
                sections.Add(axle - design.ArchRadius * MathF.Cos(MathF.PI * i / SectionsPerArch));
            }
        }

        foreach (var gap in (ReadOnlySpan<float>)
                 [
                     -halfLength + HoodFrontDistance, design.DoorStart, design.DoorEnd,
                     halfLength - TrunkEndDistance - GapWidth
                 ])
        {
            sections.RemoveAll(z => MathF.Abs(z - gap - GapWidth / 2f) < SectionDistance / 3f);
            sections.AddRange([gap, gap + GapWidth]);
        }

        sections.Sort();
        return [.. sections];
    }

    private static void WriteSection(CarDesign design, float z, CarSkin skin, int section)
    {
        var top = design.Top.Get(z);
        var edge = top - Crown;
        var (bottom, flare) = GetArch(design, z);

        // Low noses would turn the side upside down.
        var shoulder = MathF.Max(edge - EdgeRadius, bottom + 0.02f);
        var width = design.Side.Get(z) + flare;
        skin[section, 0] = new Vector3(WheelHouseDepth, bottom, z);

        for (var i = 0; i < SidePointCount; i++)
        {
            var share = SideShares[i];
            var y = float.Lerp(Bottom, shoulder, share);
            skin[section, 1 + i] = new Vector3(
                width - SideInset.Get((MathF.Max(y, bottom) - Bottom) / (shoulder - Bottom)),
                MathF.Max(y, bottom),
                z);
        }

        skin.WriteTop(section, SidePointCount, edge, top, EdgeRadius, EdgeSteps, TopShares);
    }

    /// <summary>Lets the sections near an end follow the shape of its bumper.</summary>
    private static void BendEnd(CarEnd end, CarDesign design, float z, CarSkin skin, int section)
    {
        var nearness = MathF.Max(1f - (design.BodySize.Z / 2f - MathF.Abs(z)) / BumperDepth, 0f);

        for (var i = 0; i < SectionPointCount && nearness > 0f; i++)
        {
            // The middle of the top bulges with the end below it.
            var point = skin[section, i];
            var shift = end.GetPoint(point.X, point.Y).Z - MathF.Sign(z) * design.BodySize.Z / 2f;
            skin[section, i] = point with { Z = z + shift * nearness * nearness };
        }
    }

    /// <summary>Closes the body behind the wheels.</summary>
    private static void AddWheelHouses(CarShapeBuilder builder, CarDesign design)
    {
        foreach (var axle in (ReadOnlySpan<float>)[-design.AxleDistance, design.AxleDistance])
        {
            for (var i = 0; i < SectionsPerArch; i++)
            {
                var (start, end) = (GetPoint(i), GetPoint(i + 1));
                builder.AddMirroredQuad(
                    start,
                    end,
                    end with { Position = end.Position with { Y = Bottom } },
                    start with { Position = start.Position with { Y = Bottom } },
                    CarMaterial.Shadow);
            }

            SurfacePoint GetPoint(int index)
            {
                var (sine, cosine) = MathF.SinCos(MathF.PI * index / SectionsPerArch);

                return new SurfacePoint(
                    new Vector3(
                        WheelHouseDepth,
                        design.AxleHeight + design.ArchRadius * sine,
                        axle - design.ArchRadius * cosine),
                    Vector3.UnitX);
            }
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

    private static void AddDetails(CarShapeBuilder builder, CarDesign design)
    {
        // Mirrors on short arms, with the glass at the back.
        var mirror = new Vector3(0.94f, design.Top.Get(design.DoorStart + 0.16f) + 0.09f, design.DoorStart + 0.16f);
        builder.AddMirroredEllipsoid(mirror, new Vector3(0.105f, 0.062f, 0.065f), CarMaterial.Painted);
        builder.AddMirroredBox(
            mirror + new Vector3(-0.1f, -0.045f, 0f), new Vector3(0.06f, 0.012f, 0.02f), yaw: 0f, CarMaterial.Plastic);
        builder.AddMirroredBox(
            mirror + new Vector3(0f, 0f, 0.052f), new Vector3(0.078f, 0.042f, 0.012f), yaw: 0f, CarMaterial.Smoked);

        // Door handles just above the sharp line of the side.
        var handle = design.DoorEnd - 0.14f;
        builder.AddMirroredBox(
            new Vector3(
                design.Side.Get(handle),
                float.Lerp(Bottom, design.Top.Get(handle) - Crown - EdgeRadius, 0.8f),
                handle),
            new Vector3(0.01f, 0.012f, 0.075f),
            yaw: 0f,
            CarMaterial.Plastic);

        // Door sills between the wheels.
        builder.AddMirroredBox(
            new Vector3(design.Side.Get(0f) - 0.04f, Bottom + 0.005f, 0f),
            new Vector3(0.05f, 0.022f, design.AxleDistance - design.ArchRadius - 0.03f),
            yaw: 0f,
            CarMaterial.Plastic);

        if (design.HasLightBar)
        {
            builder.AddBox(
                GetLightBarCenter(design), new Vector3(0.08f, 0.05f, 0.1f), Quaternion.Identity, CarMaterial.Plastic);
        }
    }
}
