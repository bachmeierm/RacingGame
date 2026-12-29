namespace RacingGame.Rendering;

/// <summary>The parts of a frame whose GPU time is measured.</summary>
public enum RenderPass
{
    Shadows,
    Fog,
    Reflection,
    Scene,
    Bloom,
    ToneMapping,
    UserInterface
}
