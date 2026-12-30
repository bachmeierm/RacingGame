using System.Numerics;

namespace RacingGame.Cars;

/// <param name="Model">The shape.</param>
/// <param name="Color">The linear RGB color of the paint.</param>
/// <param name="HasLights">Whether the lamps are on.</param>
/// <param name="Gloss">1 for a glossy paint, less for a matte one.</param>
internal readonly record struct CarLook(CarModel Model, Vector3 Color, bool HasLights, float Gloss = 1f);
