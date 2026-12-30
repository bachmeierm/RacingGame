using System.Numerics;

namespace RacingGame.Cars;

/// <summary>Calculates what is at the back of a car: lamps, number plate, diffuser, exhaust and wing.</summary>
internal static class CarRearShape
{
    private const int DiffuserFinCount = 5;

    public static void Add(CarShapeBuilder builder, CarDesign design)
    {
        var end = CarEnd.CreateBack(design);
        AddLamps(builder, design.Lamps, end, end.Top - 0.23f * end.Height);
        AddPlate(builder, end, end.Top - 0.52f * end.Height);
        AddDiffuser(builder, end);
        AddExhaust(builder, design);

        if (design.WingHeight > 0f)
        {
            AddWing(builder, design, design.WingHeight, halfWidth: 0.78f, CarMaterial.Plastic, CarMaterial.Painted);
        }
    }

    private static void AddLamps(CarShapeBuilder builder, CarLampStyle style, CarEnd end, float y)
    {
        // A dark panel between the edge of the trunk and the bumper.
        var side = end.Width - 0.03f;
        end.AddPanel(builder, 0f, side, y, 0.062f, 0.012f, CarMaterial.Smoked);

        switch (style)
        {
            case CarLampStyle.Round:
                AddRoundLamp(builder, end, side - 0.085f, y, radius: 0.056f);
                AddRoundLamp(builder, end, side - 0.225f, y, radius: 0.056f);
                break;

            case CarLampStyle.Bar:
                end.AddPanel(builder, 0f, side - 0.02f, y + 0.015f, 0.011f, 0.02f, CarMaterial.Taillamp);
                end.AddPanel(builder, side - 0.2f, side - 0.02f, y - 0.022f, 0.009f, 0.02f, CarMaterial.Taillamp);
                break;

            case CarLampStyle.Block:
                end.AddPanel(builder, side - 0.26f, side - 0.02f, y + 0.008f, 0.036f, 0.02f, CarMaterial.Taillamp);
                end.AddPanel(builder, side - 0.35f, side - 0.27f, y + 0.008f, 0.036f, 0.02f, CarMaterial.Chrome);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(style), style, message: null);
        }
    }

    /// <summary>Adds a shining ring around a dark one, and a smaller lamp in the middle.</summary>
    private static void AddRoundLamp(CarShapeBuilder builder, CarEnd end, float x, float y, float radius) =>
        end.AddMirroredTurned(
            builder,
            x,
            y,
            [
                (0f, radius, CarMaterial.Chrome),
                (0.026f, radius * 0.96f, CarMaterial.Taillamp),
                (0.026f, radius * 0.7f, CarMaterial.Smoked),
                (0.014f, radius * 0.62f, CarMaterial.Smoked),
                (0.014f, radius * 0.4f, CarMaterial.Taillamp),
                (0.024f, radius * 0.3f, CarMaterial.Taillamp),
                (0.026f, 0f, CarMaterial.Taillamp)
            ]);

    private static void AddPlate(CarShapeBuilder builder, CarEnd end, float y)
    {
        end.AddPanel(builder, 0f, 0.2f, y, 0.058f, 0.008f, CarMaterial.Plastic);
        end.AddPanel(builder, 0f, 0.185f, y, 0.045f, 0.013f, CarMaterial.Plate);
    }

    private static void AddDiffuser(CarShapeBuilder builder, CarEnd end)
    {
        var y = CarBodyShape.Bottom + 0.03f;
        end.AddPanel(builder, 0f, 0.4f, y, 0.055f, 0.02f, CarMaterial.Shadow);

        for (var i = 0; i < DiffuserFinCount; i++)
        {
            var x = (i - (DiffuserFinCount - 1) / 2f) * 0.17f;
            builder.AddBox(
                end.GetPoint(x, y - 0.015f),
                new Vector3(0.006f, 0.06f, 0.07f),
                Quaternion.Identity,
                CarMaterial.Plastic);
        }
    }

    private static void AddExhaust(CarShapeBuilder builder, CarDesign design)
    {
        const float radius = 0.045f;
        ReadOnlySpan<(float Along, float Radius, CarMaterial Material)> profile =
        [
            (-0.12f, radius, CarMaterial.Chrome),
            (0.04f, radius, CarMaterial.Chrome),
            (0.04f, radius * 0.84f, CarMaterial.Shadow),
            (-0.06f, radius * 0.8f, CarMaterial.Shadow),
            (-0.06f, 0f, CarMaterial.Shadow)
        ];
        var center = new Vector3(0.52f, -design.BodySize.Y / 2f + 0.09f, design.BodySize.Z / 2f);

        builder.AddTurned(center, Quaternion.Identity, profile);
        builder.AddTurned(center with { X = -center.X }, Quaternion.Identity, profile);
    }

    /// <summary>Adds a wing on two supports.</summary>
    /// <param name="builder">Receives it.</param>
    /// <param name="design">The car below it.</param>
    /// <param name="height">Its height above the trunk.</param>
    /// <param name="halfWidth">Half of its width.</param>
    /// <param name="blade">What the wing is made of.</param>
    /// <param name="plate">What the plates at its ends are made of.</param>
    public static void AddWing(
        CarShapeBuilder builder,
        CarDesign design,
        float height,
        float halfWidth,
        CarMaterial blade,
        CarMaterial plate)
    {
        var top = design.Top.Get(design.BodySize.Z / 2f);
        var center = new Vector3(0f, top + height, design.BodySize.Z / 2f - 0.12f);
        var tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.12f);

        builder.AddBox(center, new Vector3(halfWidth, 0.014f, 0.15f), tilt, blade);
        builder.AddMirroredBox(
            center + new Vector3(halfWidth, -0.03f, 0f), new Vector3(0.01f, 0.05f, 0.15f), yaw: 0f, plate);
        builder.AddMirroredBox(
            center + new Vector3(0.45f, -height / 2f, 0f),
            new Vector3(0.012f, height / 2f, 0.07f),
            yaw: 0f,
            CarMaterial.Plastic);
    }
}
