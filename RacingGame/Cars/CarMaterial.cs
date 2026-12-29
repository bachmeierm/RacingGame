using System.Numerics;
using RacingGame.Rendering;

namespace RacingGame.Cars;

/// <summary>What a part of a car is made of.</summary>
/// <param name="Color">The linear RGB color.</param>
/// <param name="Gloss">How strongly it mirrors, from 0 to 1.</param>
/// <param name="Paint">1 if it has the color of the car instead.</param>
/// <param name="Lamp">The lamp that lets it shine.</param>
internal readonly record struct CarMaterial(
    Vector3 Color,
    float Gloss = 0f,
    float Paint = 0f,
    CarLamp Lamp = CarLamp.None)
{
    public static readonly CarMaterial Painted = new(Vector3.One, Gloss: 1f, Paint: 1f);
    public static readonly CarMaterial Glass = new(new Vector3(0.006f, 0.008f, 0.011f), Gloss: 1f);
    public static readonly CarMaterial Plastic = new(new Vector3(0.018f, 0.018f, 0.02f), Gloss: 0.25f);
    public static readonly CarMaterial Shadow = new(new Vector3(0.004f, 0.004f, 0.005f));
    public static readonly CarMaterial Rubber = new(new Vector3(0.022f, 0.022f, 0.024f));
    public static readonly CarMaterial Metal = new(new Vector3(0.3f, 0.31f, 0.33f), Gloss: 0.8f);
    public static readonly CarMaterial Headlamp = new(new Vector3(0.7f, 0.7f, 0.7f), 1f, 0f, CarLamp.Headlamp);
    public static readonly CarMaterial Taillamp = new(new Vector3(0.2f, 0.01f, 0.01f), 1f, 0f, CarLamp.Taillamp);
}
