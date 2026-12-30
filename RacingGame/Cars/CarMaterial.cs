using System.Numerics;
using RacingGame.Rendering;

namespace RacingGame.Cars;

/// <summary>What a part of a car is made of.</summary>
/// <param name="Color">The linear RGB color.</param>
/// <param name="Gloss">How strongly it mirrors, from 0 to 1.</param>
/// <param name="Paint">1 if it has the color of the car instead.</param>
/// <param name="Lamp">The lamp that lets it shine.</param>
/// <param name="IsGlass">Whether what is behind it stays visible.</param>
internal readonly record struct CarMaterial(
    Vector3 Color,
    float Gloss = 0f,
    float Paint = 0f,
    CarLamp Lamp = CarLamp.None,
    bool IsGlass = false)
{
    public static readonly CarMaterial Painted = new(Vector3.One, Gloss: 1f, Paint: 1f);
    public static readonly CarMaterial Glass = new(
        new Vector3(0.006f, 0.008f, 0.011f), Gloss: 1f, IsGlass: true);

    /// <summary>The dark covers of lamps.</summary>
    public static readonly CarMaterial Smoked = new(new Vector3(0.008f, 0.008f, 0.01f), Gloss: 0.8f);

    public static readonly CarMaterial Plastic = new(new Vector3(0.018f, 0.018f, 0.02f), Gloss: 0.25f);
    public static readonly CarMaterial Carbon = new(new Vector3(0.011f, 0.011f, 0.013f), Gloss: 0.9f);
    public static readonly CarMaterial Shadow = new(new Vector3(0.004f, 0.004f, 0.005f));
    public static readonly CarMaterial Rubber = new(new Vector3(0.022f, 0.022f, 0.024f));
    public static readonly CarMaterial Metal = new(new Vector3(0.3f, 0.31f, 0.33f), Gloss: 0.8f);
    public static readonly CarMaterial Disc = new(new Vector3(0.09f, 0.09f, 0.1f), Gloss: 0.4f);
    public static readonly CarMaterial Chrome = new(new Vector3(0.24f, 0.245f, 0.26f), Gloss: 1f);
    public static readonly CarMaterial Gold = new(new Vector3(0.42f, 0.24f, 0.05f), Gloss: 0.8f);
    public static readonly CarMaterial White = new(new Vector3(0.6f, 0.6f, 0.62f), Gloss: 0.4f);

    /// <summary>The covers and struts of a tuned engine.</summary>
    public static readonly CarMaterial Red = new(new Vector3(0.42f, 0.015f, 0.012f), Gloss: 0.8f);

    public static readonly CarMaterial Interior = new(new Vector3(0.02f, 0.02f, 0.023f));
    public static readonly CarMaterial Seat = new(new Vector3(0.05f, 0.047f, 0.048f));
    public static readonly CarMaterial Driver = new(new Vector3(0.09f, 0.07f, 0.06f));
    public static readonly CarMaterial Plate = new(new Vector3(0.5f, 0.5f, 0.46f), Gloss: 0.3f);
    public static readonly CarMaterial Display = new(new Vector3(0.1f, 0.5f, 0.6f), 0f, 0f, CarLamp.Display);
    public static readonly CarMaterial Headlamp = new(new Vector3(0.7f, 0.7f, 0.7f), 1f, 0f, CarLamp.Headlamp);
    public static readonly CarMaterial Taillamp = new(new Vector3(0.2f, 0.01f, 0.01f), 1f, 0f, CarLamp.Taillamp);
}
