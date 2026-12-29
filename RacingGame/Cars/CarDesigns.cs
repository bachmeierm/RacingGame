using System.Numerics;

namespace RacingGame.Cars;

/// <summary>The cars of the game. None of them copies a real one.</summary>
internal static class CarDesigns
{
    /// <summary>A compact coupe with a long hood.</summary>
    public static readonly CarDesign Player = new()
    {
        BodySize = new Vector3(1.8f, 0.7f, 4.2f),
        Top = new Curve((-2.1f, 0.1f), (-1.85f, 0.2f), (-0.8f, 0.33f), (0.4f, 0.36f), (1.5f, 0.42f), (2.1f, 0.4f)),
        Side = new Curve(
            (-2.1f, 0.7f), (-1.85f, 0.82f), (-1.3f, 0.86f), (0f, 0.84f), (1.3f, 0.88f), (1.9f, 0.85f), (2.1f, 0.78f)),
        Roof = new Curve((-0.85f, 0.3f), (0.05f, 0.76f), (0.45f, 0.79f), (0.9f, 0.73f), (1.8f, 0.38f)),
        SillWidth = 0.76f,
        RoofWidth = 0.55f,
        RoofStart = 0.02f,
        RoofEnd = 0.85f,
        AxleDistance = 1.3f,
        AxleHeight = -0.17f,
        ArchRadius = 0.37f,
        FlareWidth = 0.055f,
        WingHeight = 0f,
        Lamps = CarLampStyle.Round,
        HasRearSeats = false,
        HasLightBar = false
    };

    /// <summary>A flat wedge with a wing and its cabin far in front.</summary>
    public static readonly CarDesign Rival = new()
    {
        BodySize = new Vector3(1.8f, 0.7f, 4.2f),
        Top = new Curve((-2.1f, 0f), (-1.7f, 0.14f), (-1.0f, 0.27f), (0.4f, 0.36f), (1.4f, 0.45f), (2.1f, 0.42f)),
        Side = new Curve(
            (-2.1f, 0.74f), (-1.8f, 0.85f), (-1.3f, 0.87f), (0f, 0.83f), (1.3f, 0.9f), (2.1f, 0.84f)),
        Roof = new Curve((-1.15f, 0.22f), (-0.15f, 0.69f), (0.25f, 0.72f), (0.7f, 0.67f), (1.7f, 0.42f)),
        SillWidth = 0.77f,
        RoofWidth = 0.52f,
        RoofStart = -0.17f,
        RoofEnd = 0.62f,
        AxleDistance = 1.3f,
        AxleHeight = -0.17f,
        ArchRadius = 0.375f,
        FlareWidth = 0.06f,
        WingHeight = 0.24f,
        Lamps = CarLampStyle.Bar,
        HasRearSeats = false,
        HasLightBar = false
    };

    /// <summary>A high sedan that nobody turns around for.</summary>
    public static readonly CarDesign Traffic = new()
    {
        BodySize = new Vector3(1.8f, 0.7f, 4.2f),
        Top = new Curve((-2.1f, 0.2f), (-1.9f, 0.3f), (-0.9f, 0.4f), (0.4f, 0.42f), (1.4f, 0.44f), (2.1f, 0.4f)),
        Side = new Curve((-2.1f, 0.74f), (-1.85f, 0.83f), (-1.3f, 0.85f), (1.3f, 0.86f), (1.9f, 0.84f), (2.1f, 0.77f)),
        Roof = new Curve((-1.0f, 0.38f), (-0.25f, 0.9f), (0.3f, 0.95f), (0.85f, 0.9f), (1.5f, 0.42f)),
        SillWidth = 0.77f,
        RoofWidth = 0.6f,
        RoofStart = -0.25f,
        RoofEnd = 0.88f,
        AxleDistance = 1.3f,
        AxleHeight = -0.17f,
        ArchRadius = 0.37f,
        FlareWidth = 0.02f,
        WingHeight = 0f,
        Lamps = CarLampStyle.Block,
        HasRearSeats = true,
        HasLightBar = false
    };

    /// <summary>A wide sedan with a light bar.</summary>
    public static readonly CarDesign Patrol = new()
    {
        BodySize = new Vector3(1.8f, 0.7f, 4.2f),
        Top = new Curve((-2.1f, 0.18f), (-1.9f, 0.28f), (-0.8f, 0.38f), (0.4f, 0.4f), (1.5f, 0.45f), (2.1f, 0.42f)),
        Side = new Curve((-2.1f, 0.78f), (-1.85f, 0.86f), (-1.3f, 0.87f), (1.3f, 0.88f), (1.9f, 0.86f), (2.1f, 0.8f)),
        Roof = new Curve((-0.95f, 0.36f), (-0.1f, 0.84f), (0.4f, 0.88f), (0.95f, 0.83f), (1.65f, 0.42f)),
        SillWidth = 0.78f,
        RoofWidth = 0.6f,
        RoofStart = -0.1f,
        RoofEnd = 0.93f,
        AxleDistance = 1.3f,
        AxleHeight = -0.17f,
        ArchRadius = 0.37f,
        FlareWidth = 0.05f,
        WingHeight = 0f,
        Lamps = CarLampStyle.Block,
        HasRearSeats = true,
        HasLightBar = true
    };

    /// <summary>A high box of the police with an upright front.</summary>
    public static readonly CarDesign Suv = new()
    {
        BodySize = new Vector3(1.8f, 0.7f, 4.2f),
        Top = new Curve((-2.1f, 0.38f), (-1.95f, 0.5f), (-0.9f, 0.56f), (0.4f, 0.58f), (1.6f, 0.6f), (2.1f, 0.58f)),
        Side = new Curve((-2.1f, 0.82f), (-1.9f, 0.88f), (-1.3f, 0.89f), (1.3f, 0.89f), (1.95f, 0.88f), (2.1f, 0.84f)),
        Roof = new Curve((-1.0f, 0.54f), (-0.4f, 1.16f), (0.3f, 1.2f), (1.6f, 1.16f), (2.0f, 0.6f)),
        SillWidth = 0.8f,
        RoofWidth = 0.68f,
        RoofStart = -0.4f,
        RoofEnd = 1.6f,
        AxleDistance = 1.3f,
        AxleHeight = -0.17f,
        ArchRadius = 0.39f,
        FlareWidth = 0.07f,
        WingHeight = 0f,
        Lamps = CarLampStyle.Block,
        HasRearSeats = true,
        HasLightBar = true
    };
}
