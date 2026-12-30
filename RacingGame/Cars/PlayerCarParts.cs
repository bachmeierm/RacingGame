using System.Numerics;

namespace RacingGame.Cars;

/// <summary>
/// The parts that the player can choose for their car, in the order of <c>Data/styles.json</c>. The first of each kind
/// is what the car has from the beginning.
/// </summary>
internal static class PlayerCarParts
{
    /// <summary>The colors of the light below the car in linear RGB. The first one is dark.</summary>
    public static readonly Vector3[] UnderglowColors =
    [
        Vector3.Zero,
        new(0.02f, 0.75f, 1f),
        new(1f, 0.03f, 0.5f),
        new(0.05f, 1f, 0.12f),
        new(0.4f, 0.05f, 1f),
        new(1f, 0.3f, 0.02f)
    ];

    public static readonly RimDesign[] Rims =
    [
        RimDesign.Stock,
        new(3, MathF.Tau / 12f, 0.032f, 0.04f, CarMaterial.White, CarMaterial.White),
        new(8, 0.06f, 0.008f, 0.05f, CarMaterial.Gold, CarMaterial.Chrome),
        new(5, 0.045f, 0.022f, 0.075f, CarMaterial.Smoked, CarMaterial.Red),
        new(9, MathF.Tau / 36f, 0.014f, 0.012f, CarMaterial.Chrome, CarMaterial.Chrome)
    ];

    private static readonly Action<CarShapeBuilder>[] Spoilers =
    [
        _ => { },
        AddLip,
        builder => CarRearShape.AddWing(
            builder, Design, height: 0.15f, halfWidth: 0.76f, CarMaterial.Painted, CarMaterial.Painted),
        AddRacingWing
    ];

    private static readonly (CarMaterial Material, Action<CarShapeBuilder, CarDesign>? AddDetails)[] Hoods =
    [
        (CarMaterial.Painted, null),
        (CarMaterial.Painted, AddVents),
        (CarMaterial.Painted, AddScoop),
        (CarMaterial.Carbon, AddVents)
    ];

    public static int SpoilerCount => Spoilers.Length;

    public static int HoodCount => Hoods.Length;

    private static CarDesign Design => CarDesigns.Player;

    public static CarShape CreateBody() => CarBodyShape.CreateWithoutHood(Design);

    public static CarShape CreateHood(int index) =>
        CarBodyShape.CreateHood(Design, Hoods[index].Material, Hoods[index].AddDetails);

    public static CarShape CreateSpoiler(int index)
    {
        var builder = new CarShapeBuilder();
        Spoilers[index](builder);

        return builder.Build();
    }

    /// <summary>The light strips below the car. They shine like headlamps.</summary>
    public static CarShape CreateUnderglow()
    {
        var builder = new CarShapeBuilder();
        var length = Design.AxleDistance - Design.ArchRadius - 0.06f;
        builder.AddMirroredBox(
            new Vector3(Design.Side.Get(0f) - 0.06f, CarBodyShape.Bottom - 0.03f, 0f),
            new Vector3(0.012f, 0.01f, length),
            yaw: 0f,
            CarMaterial.Headlamp);

        return builder.Build();
    }

    /// <summary>Lets the end of the trunk rise.</summary>
    private static void AddLip(CarShapeBuilder builder)
    {
        var end = Design.BodySize.Z / 2f;
        var tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -0.42f);
        builder.AddBox(
            new Vector3(0f, Design.Top.Get(end) + 0.012f, end - 0.06f),
            new Vector3(0.62f, 0.01f, 0.1f),
            tilt,
            CarMaterial.Painted);
        builder.AddMirroredBox(
            new Vector3(0.62f, Design.Top.Get(end), end - 0.06f),
            new Vector3(0.012f, 0.035f, 0.09f),
            yaw: 0f,
            CarMaterial.Painted);
    }

    private static void AddRacingWing(CarShapeBuilder builder)
    {
        CarRearShape.AddWing(builder, Design, height: 0.33f, halfWidth: 0.84f, CarMaterial.Carbon, CarMaterial.Carbon);

        // A second, smaller blade above the end of the first one.
        var end = Design.BodySize.Z / 2f;
        builder.AddBox(
            new Vector3(0f, Design.Top.Get(end) + 0.375f, end + 0.05f),
            new Vector3(0.84f, 0.01f, 0.05f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitX, -0.5f),
            CarMaterial.Carbon);
    }

    /// <summary>Adds slots on both sides, each behind a small fin.</summary>
    private static void AddVents(CarShapeBuilder builder, CarDesign design)
    {
        const float x = 0.34f;

        for (var i = 0; i < 4; i++)
        {
            var z = -1.42f + i * 0.09f;
            var slope = GetSlope(design, z);
            var place = new Vector3(x, CarBodyShape.GetHoodHeight(design, x, z), z);

            foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
            {
                var center = place with { X = side * x };
                builder.AddBox(
                    center,
                    new Vector3(0.13f, 0.004f, 0.026f),
                    Quaternion.CreateFromAxisAngle(Vector3.UnitX, -slope),
                    CarMaterial.Shadow);
                builder.AddBox(
                    center + new Vector3(0f, 0.012f, -0.012f),
                    new Vector3(0.13f, 0.004f, 0.03f),
                    Quaternion.CreateFromAxisAngle(Vector3.UnitX, -slope - 0.3f),
                    CarMaterial.Carbon);
            }
        }
    }

    /// <summary>Adds an air intake that opens to the front and flattens to the back.</summary>
    private static void AddScoop(CarShapeBuilder builder, CarDesign design)
    {
        const float front = -1.5f;
        const float back = -0.98f;
        const float halfWidth = 0.21f;
        const float height = 0.075f;
        const int count = 6;

        for (var i = 0; i < count; i++)
        {
            var (start, end) = (GetRidge(i), GetRidge(i + 1));
            var normal = Vector3.Normalize(
                new Vector3(0f, end.Z - start.Z, start.Y - end.Y));
            var inwards = new Vector3(0.035f, 0f, 0f);
            var side = new Vector3(0.9f, 0.4f, 0f);
            var (startFoot, endFoot) = (GetFoot(start), GetFoot(end));

            builder.AddMirroredQuad(
                new SurfacePoint(start - inwards, normal),
                new SurfacePoint(end - inwards, normal),
                new SurfacePoint(end with { X = 0f }, normal),
                new SurfacePoint(start with { X = 0f }, normal),
                CarMaterial.Painted);
            builder.AddMirroredQuad(
                new SurfacePoint(start - inwards, Vector3.Normalize(side)),
                new SurfacePoint(end - inwards, Vector3.Normalize(side)),
                new SurfacePoint(endFoot, Vector3.Normalize(side)),
                new SurfacePoint(startFoot, Vector3.Normalize(side)),
                CarMaterial.Painted);
        }

        var opening = GetRidge(0);
        var normalToFront = -Vector3.UnitZ;
        builder.AddMirroredQuad(
            new SurfacePoint(opening - new Vector3(0.035f, 0f, 0f), normalToFront),
            new SurfacePoint(opening with { X = 0f }, normalToFront),
            new SurfacePoint(GetFoot(opening) with { X = 0f }, normalToFront),
            new SurfacePoint(GetFoot(opening), normalToFront),
            CarMaterial.Shadow);

        // The upper edge of the opening.
        builder.AddBox(
            opening with { X = 0f }, new Vector3(halfWidth - 0.035f, 0.007f, 0.012f), Quaternion.Identity,
            CarMaterial.Carbon);

        Vector3 GetRidge(int index)
        {
            var share = index / (float)count;
            var z = float.Lerp(front, back, share);
            var rise = height * (1f - share * share);

            return new Vector3(halfWidth, CarBodyShape.GetHoodHeight(design, 0f, z) + rise, z);
        }

        Vector3 GetFoot(Vector3 ridge) =>
            ridge with { Y = CarBodyShape.GetHoodHeight(design, halfWidth, ridge.Z) - 0.005f };
    }

    /// <returns>How far the hood falls towards the front, in radians.</returns>
    private static float GetSlope(CarDesign design, float z) =>
        MathF.Atan((design.Top.Get(z + 0.05f) - design.Top.Get(z - 0.05f)) / 0.1f);
}
