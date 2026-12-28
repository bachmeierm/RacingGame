using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A lamp or window of a distant city. It is only visible itself and does not light anything.</summary>
/// <param name="Position">The position relative to the middle of the city at sea level.</param>
/// <param name="Radius">Half of the width in meters.</param>
/// <param name="Color">The linear RGB color, multiplied by the brightness.</param>
/// <remarks>Must match City.hlsl.</remarks>
public readonly record struct CityLight(Vector3 Position, float Radius, Vector3 Color);
