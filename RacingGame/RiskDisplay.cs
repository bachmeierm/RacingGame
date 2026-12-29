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
    private const uint Shadow = 0xC0000000;

    private readonly ImFontPtr font;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public RiskDisplay(float scale, Func<float, ImFontPtr> addFont) => font = addFont(MathF.Round(FontSize * scale));

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="risk">What the player risks.</param>
    public void Draw(Vector2 windowSize, RiskyDriving risk)
    {
        var center = new Vector2(windowSize.X / 2f, windowSize.Y * HeightShare);

        if (risk.IsOncoming)
        {
            Draw(center, "GEGENVERKEHR", Yellow);
        }

        if (risk.HasNearMiss)
        {
            Draw(center - new Vector2(0f, font.FontSize * LineSpacing), "KNAPP VORBEI!", Blue);
        }
    }

    private void Draw(Vector2 center, ReadOnlySpan<char> text, uint color)
    {
        ImGui.PushFont(font);
        var position = center - ImGui.CalcTextSize(text) / 2f;
        ImGui.PopFont();

        position = new Vector2(MathF.Round(position.X), MathF.Round(position.Y));
        var drawList = ImGui.GetBackgroundDrawList();
        drawList.PushTextureID(font.ContainerAtlas.TexID);
        drawList.AddText(font, font.FontSize, position + new Vector2(font.FontSize / 13f), Shadow, text);
        drawList.AddText(font, font.FontSize, position, color, text);
        drawList.PopTextureID();
    }
}
