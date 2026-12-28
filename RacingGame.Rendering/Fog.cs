namespace RacingGame.Rendering;

/// <summary>The fog, which is thick in valleys and thin on mountains.</summary>
/// <param name="Density">The share of the light that gets lost per meter at height 0, as an exponent.</param>
/// <param name="Height">The height in meters over which the density falls to about a third.</param>
/// <param name="Patchiness">From 0 for even fog to 1 for separate clouds.</param>
/// <param name="Brightness">The share of the light of moon and sky that the fog shows.</param>
/// <param name="LampBrightness">The share of the light of lamps that the fog shows.</param>
public readonly record struct Fog(
    float Density,
    float Height,
    float Patchiness,
    float Brightness,
    float LampBrightness);
