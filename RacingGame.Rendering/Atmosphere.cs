using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>The light of the night, without any lamps.</summary>
/// <param name="MoonDirection">The normalized direction to the moon.</param>
/// <param name="MoonColor">The light of the moon in linear RGB, multiplied by its brightness.</param>
/// <param name="SkyColor">The weak light from everywhere else in linear RGB, multiplied by its brightness.</param>
/// <param name="Fog">The fog that these lights and the lamps shine through.</param>
public readonly record struct Atmosphere(Vector3 MoonDirection, Vector3 MoonColor, Vector3 SkyColor, Fog Fog);
