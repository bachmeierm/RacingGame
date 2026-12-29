using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Traffic;

namespace RacingGame;

/// <summary>Tells the player that risky driving fills the boost. Does not allocate.</summary>
internal sealed class RiskDisplay
{
    // In pixels of the built-in font, whose size must be a multiple of 13.
    private const float FontSize = 26f;

    // Relative to the height of the window, below the car.
    private const float HeightShare = 0.86f;
    private const float LineSpacing = 1.3f;

    private const uint Yellow = 0xFF20C8FF;
    private const uint Blue = 0xFFFFD890;

    private readonly HudText text;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public RiskDisplay(float scale, Func<float, ImFontPtr> addFont) => text = new HudText(FontSize, scale, addFont);

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="risk">What the player risks.</param>
    public void Draw(Vector2 windowSize, RiskyDriving risk)
    {
        var top = new Vector2(windowSize.X / 2f, windowSize.Y * HeightShare - text.Height / 2f);

        if (risk.IsOncoming)
        {
            text.DrawCentered(top, "GEGENVERKEHR", Yellow);
        }

        if (risk.HasNearMiss)
        {
            text.DrawCentered(top - new Vector2(0f, text.Height * LineSpacing), "KNAPP VORBEI!", Blue);
        }
    }
}
