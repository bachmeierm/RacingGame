namespace RacingGame.Rendering;

/// <summary>The dents in the body of a car. Unused ones have no depth.</summary>
/// <remarks>Must match Car.hlsli.</remarks>
public readonly record struct CarDents(CarDent First, CarDent Second, CarDent Third, CarDent Fourth)
{
    public const int Count = 4;
}
