namespace RacingGame.Cars;

/// <summary>Calculates what is at the front of a car: lamps, air intakes and the splitter.</summary>
internal static class CarFrontShape
{
    private const float MaxIntakeHalfHeight = 0.1f;

    public static void Add(CarShapeBuilder builder, CarDesign design)
    {
        var end = CarEnd.CreateFront(design);
        AddLamps(builder, design.Lamps, end, end.Top - 0.27f * end.Height);
        AddIntakes(builder, end, end.Top - 0.7f * end.Height, MathF.Min(end.Height * 0.17f, MaxIntakeHalfHeight));

        // The splitter.
        end.AddPanel(builder, 0f, end.Width, CarBodyShape.Bottom, 0.011f, 0.055f, CarMaterial.Plastic);
    }

    private static void AddLamps(CarShapeBuilder builder, CarLampStyle style, CarEnd end, float y)
    {
        var side = end.Width - 0.015f;

        switch (style)
        {
            case CarLampStyle.Round:
                end.AddPanel(builder, side - 0.3f, side, y, 0.056f, 0.004f, CarMaterial.Smoked);
                AddRoundLamp(builder, end, side - 0.085f, y, radius: 0.05f);
                AddRoundLamp(builder, end, side - 0.215f, y, radius: 0.045f);
                break;

            case CarLampStyle.Bar:
                end.AddPanel(builder, side - 0.38f, side, y, 0.032f, 0.004f, CarMaterial.Smoked);
                end.AddPanel(builder, side - 0.36f, side - 0.01f, y + 0.016f, 0.007f, 0.01f, CarMaterial.Headlamp);
                end.AddPanel(builder, side - 0.16f, side - 0.03f, y - 0.01f, 0.01f, 0.01f, CarMaterial.Headlamp);
                break;

            case CarLampStyle.Block:
                end.AddPanel(builder, side - 0.32f, side, y, 0.056f, 0.004f, CarMaterial.Smoked);
                AddRoundLamp(builder, end, side - 0.09f, y, radius: 0.046f);
                end.AddPanel(builder, side - 0.3f, side - 0.16f, y, 0.034f, 0.01f, CarMaterial.Chrome);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(style), style, message: null);
        }
    }

    /// <summary>Adds a chrome ring, a dark funnel behind it and the lens in its middle.</summary>
    private static void AddRoundLamp(CarShapeBuilder builder, CarEnd end, float x, float y, float radius) =>
        end.AddMirroredTurned(
            builder,
            x,
            y,
            [
                (0f, radius, CarMaterial.Chrome),
                (0.022f, radius * 0.97f, CarMaterial.Chrome),
                (0.022f, radius * 0.86f, CarMaterial.Chrome),
                (0.006f, radius * 0.72f, CarMaterial.Headlamp),
                (0.014f, radius * 0.4f, CarMaterial.Headlamp),
                (0.016f, 0f, CarMaterial.Headlamp)
            ]);

    private static void AddIntakes(CarShapeBuilder builder, CarEnd end, float y, float halfHeight)
    {
        const int slatCount = 3;
        var halfWidth = end.Width * 0.58f;
        end.AddPanel(builder, 0f, halfWidth, y, halfHeight, 0.004f, CarMaterial.Shadow);

        for (var i = 0; i < slatCount; i++)
        {
            var height = y + halfHeight * (i - 1f) * 0.62f;
            end.AddPanel(builder, 0f, halfWidth - 0.012f, height, 0.005f, 0.014f, CarMaterial.Plastic);
        }

        // Smaller ones for the brakes, with a fin in front of them.
        end.AddPanel(builder, halfWidth + 0.05f, end.Width - 0.03f, y, halfHeight, 0.004f, CarMaterial.Shadow);
        end.AddPanel(
            builder, halfWidth + 0.05f, end.Width - 0.03f, y - halfHeight * 0.3f, 0.006f, 0.02f, CarMaterial.Plastic);
    }
}
