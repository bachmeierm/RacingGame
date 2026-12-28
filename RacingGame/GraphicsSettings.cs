using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame;

/// <summary>The quality and the look of the picture.</summary>
internal sealed record GraphicsSettings
{
    /// <summary>Lower quality is faster.</summary>
    public required GraphicsQuality Quality { get; init; }

    /// <summary>Makes the whole picture brighter or darker.</summary>
    [ValueRange(0.2f, 8f)]
    public required float Exposure { get; init; }

    /// <summary>How much bright things glow.</summary>
    [ValueRange(0f, 10f)]
    public required float BloomStrength { get; init; }

    /// <summary>The brightness from which on things glow.</summary>
    [ValueRange(0f, 5f)]
    public required float BloomThreshold { get; init; }

    /// <summary>How far the glow reaches.</summary>
    [ValueRange(0f, 1f)]
    public required float BloomSpread { get; init; }

    // A property would be saved as well.
    public PostProcessing GetPostProcessing() => new(Exposure, BloomStrength, BloomThreshold, BloomSpread);
}
