using RacingGame.Simulation;

namespace RacingGame.Effects;

/// <summary>What tires leave behind on the road and in the air.</summary>
internal sealed record TireEffectSettings
{
    /// <summary>Tires that slide slower than this leave neither marks nor smoke.</summary>
    [ValueRange(0f, 10f, "m/s")]
    public required float MinSlipSpeed { get; init; }

    /// <summary>From this speed on, a sliding tire leaves the darkest marks and the most smoke.</summary>
    [ValueRange(1f, 40f, "m/s")]
    public required float FullSlipSpeed { get; init; }

    /// <summary>How much of the road the darkest marks cover.</summary>
    [ValueRange(0f, 1f)]
    public required float SkidMarkOpacity { get; init; }

    [ValueRange(1f, 600f, "s")]
    public required float SkidMarkLifetime { get; init; }

    /// <summary>The most clouds of smoke of a single tire.</summary>
    [ValueRange(0f, 150f, "/s")]
    public required float SmokePerSecond { get; init; }

    /// <summary>The clouds of dust that a single tire raises on loose ground.</summary>
    [ValueRange(0f, 3f, "/m")]
    public required float DustPerMeter { get; init; }

    /// <param name="slipSpeed">How fast the rubber slides over the road in m/s.</param>
    /// <returns>0 for a rolling tire up to 1 for one that slides fast.</returns>
    public float GetSlipStrength(float slipSpeed)
    {
        var range = MathF.Max(FullSlipSpeed - MinSlipSpeed, 0.1f);
        return Math.Clamp((slipSpeed - MinSlipSpeed) / range, 0f, 1f);
    }
}
