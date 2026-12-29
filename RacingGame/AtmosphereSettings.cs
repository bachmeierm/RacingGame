using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame;

/// <summary>The light of the night and of the cars, and the fog.</summary>
internal sealed record AtmosphereSettings
{
    private static readonly Vector3 MoonColor = new(0.62f, 0.78f, 1f);
    private static readonly Vector3 SkyColor = new(0.45f, 0.62f, 1f);

    /// <summary>The compass direction of the moon, clockwise from north.</summary>
    [ValueRange(0f, 360f, "°")]
    public required float MoonAzimuthDegrees { get; init; }

    /// <summary>The height of the moon above the horizon.</summary>
    [ValueRange(5f, 90f, "°")]
    public required float MoonElevationDegrees { get; init; }

    [ValueRange(0f, 2f)]
    public required float MoonBrightness { get; init; }

    /// <summary>The weak light that also reaches places without moonlight.</summary>
    [ValueRange(0f, 1f)]
    public required float SkyBrightness { get; init; }

    [ValueRange(0f, 40f)]
    public required float HeadlightBrightness { get; init; }

    [ValueRange(20f, 300f, "m")]
    public required float HeadlightRange { get; init; }

    /// <summary>The brightness without braking.</summary>
    [ValueRange(0f, 5f)]
    public required float TaillightBrightness { get; init; }

    [ValueRange(0f, 40f)]
    public required float LanternBrightness { get; init; }

    [ValueRange(5f, 60f, "m")]
    public required float LanternRange { get; init; }

    /// <summary>
    /// The brightness of high street lamps, shops and signs. They stand so close together that their light adds up.
    /// </summary>
    [ValueRange(0f, 40f)]
    public required float CityLampBrightness { get; init; }

    /// <summary>How bright the distant city and its glow are.</summary>
    [ValueRange(0f, 5f)]
    public required float CityBrightness { get; init; }

    /// <summary>How much light the fog swallows on 1 km at height 0.</summary>
    [ValueRange(0f, 40f, "/km")]
    public required float FogDensityPerKm { get; init; }

    /// <summary>The height over which the fog gets thinner to about a third.</summary>
    [ValueRange(10f, 1000f, "m")]
    public required float FogHeight { get; init; }

    /// <summary>From even fog to separate clouds.</summary>
    [ValueRange(0f, 1f)]
    public required float FogPatchiness { get; init; }

    /// <summary>How bright the fog is in the light of the moon.</summary>
    [ValueRange(0f, 1f)]
    public required float FogBrightness { get; init; }

    /// <summary>How clearly the beams of the headlights are visible.</summary>
    [ValueRange(0f, 10f)]
    public required float FogLampBrightness { get; init; }

    // A property would be saved as well.
    public Atmosphere GetAtmosphere()
    {
        var azimuth = float.DegreesToRadians(MoonAzimuthDegrees);
        var elevation = float.DegreesToRadians(MoonElevationDegrees);

        // North is -Z and east is +X.
        var direction = new Vector3(
            MathF.Sin(azimuth) * MathF.Cos(elevation),
            MathF.Sin(elevation),
            -MathF.Cos(azimuth) * MathF.Cos(elevation));

        return new Atmosphere(
            direction,
            MoonColor * MoonBrightness,
            SkyColor * SkyBrightness,
            CityBrightness,
            new Fog(FogDensityPerKm / 1000f, FogHeight, FogPatchiness, FogBrightness, FogLampBrightness));
    }
}
