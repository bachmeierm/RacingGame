using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Position">The position relative to the origin of the shape.</param>
/// <param name="Normal">The normalized direction that the surface faces.</param>
/// <param name="Color">The linear RGB color.</param>
/// <param name="Paint">1 where the color of the car replaces <paramref name="Color"/>, otherwise 0.</param>
/// <param name="Gloss">How strongly the surface mirrors its surroundings, from 0 to 1.</param>
/// <param name="Lamp">The lamp that lets this part shine.</param>
/// <remarks>Must match Car.hlsli.</remarks>
public readonly record struct CarVertex(
    Vector3 Position,
    Vector3 Normal,
    Vector3 Color,
    float Paint,
    float Gloss,
    CarLamp Lamp);
