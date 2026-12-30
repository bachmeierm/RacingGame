using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A body or a wheel of a car.</summary>
/// <param name="Shape">The number returned by <see cref="Renderer.AddCarShape"/>.</param>
/// <param name="Position">The origin of the shape relative to the camera.</param>
/// <param name="Rotation">The rotation from the shape to world space.</param>
/// <param name="Scale">Stretches the shape along its axes.</param>
/// <param name="Color">The linear RGB color of the paint.</param>
/// <param name="Gloss">How much of its clear coat the paint has, 1 for a glossy and less for a matte one.</param>
/// <param name="HeadlampGlow">The light that the headlamps give off, in linear RGB.</param>
/// <param name="TaillampGlow">The light that the taillamps give off, in linear RGB.</param>
/// <param name="Surroundings">How strongly the paint mirrors the lights of a street, from 0 to 1.</param>
/// <param name="Dents">What impacts have done to the body.</param>
/// <remarks>Must match Car.hlsli.</remarks>
public readonly record struct CarInstance(
    int Shape,
    Vector3 Position,
    Quaternion Rotation,
    Vector3 Scale,
    Vector3 Color,
    float Gloss,
    Vector3 HeadlampGlow,
    Vector3 TaillampGlow,
    float Surroundings,
    CarDents Dents = default);
