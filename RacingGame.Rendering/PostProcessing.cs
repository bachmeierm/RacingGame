namespace RacingGame.Rendering;

/// <summary>How the brightness of the scene is turned into the final picture.</summary>
/// <param name="Exposure">Multiplies the brightness of the scene.</param>
/// <param name="BloomStrength">How much of the glow is added.</param>
/// <param name="BloomThreshold">The brightness after the exposure from which on things glow.</param>
/// <param name="BloomSpread">From 0 for a narrow glow to 1 for a wide one.</param>
public readonly record struct PostProcessing(
    float Exposure,
    float BloomStrength,
    float BloomThreshold,
    float BloomSpread);
