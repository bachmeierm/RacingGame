using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Police;

namespace RacingGame;

/// <summary>Shows at the top of the picture whether the police is after the player. Does not allocate.</summary>
internal sealed class PursuitDisplay
{
    // In pixels of the built-in font, whose size must be a multiple of 13.
    private const float FontSize = 39f;

    private const float TopMargin = 24f;
    private const float BarWidth = 320f;
    private const float BarHeight = 10f;
    private const float BarSpacing = 8f;

    private const uint Red = 0xFF5060FF;
    private const uint Yellow = 0xFF20C8FF;
    private const uint Green = 0xFF60E070;
    private const uint Shadow = 0xC0000000;

    private readonly float scale;
    private readonly ImFontPtr font;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public PursuitDisplay(float scale, Func<float, ImFontPtr> addFont)
    {
        this.scale = scale;
        font = addFont(MathF.Round(FontSize * scale));
    }

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="police">What to show.</param>
    public void Draw(Vector2 windowSize, PolicePatrol police)
    {
        var pursuit = police.Pursuit;
        var top = new Vector2(windowSize.X / 2f, TopMargin * scale);

        if (pursuit.State == PursuitState.None)
        {
            if (police.HasNewResult)
            {
                var isCaught = police.LastResult == PursuitEvent.Caught;
                DrawText(top, isCaught ? "GEFASST" : "ENTKOMMEN", isCaught ? Red : Green);
            }

            return;
        }

        var isChase = pursuit.State == PursuitState.Chase;
        DrawText(top, isChase ? "VERFOLGUNG" : "SIE SUCHEN DICH", isChase ? Red : Yellow);

        if (pursuit.CaughtProgress > 0f)
        {
            DrawBar(top, pursuit.CaughtProgress, Red);
        }
        else if (pursuit.EscapeProgress > 0f)
        {
            DrawBar(top, pursuit.EscapeProgress, Green);
        }
    }

    private void DrawText(Vector2 top, ReadOnlySpan<char> text, uint color)
    {
        ImGui.PushFont(font);
        var width = ImGui.CalcTextSize(text).X;
        ImGui.PopFont();

        var position = new Vector2(MathF.Round(top.X - width / 2f), MathF.Round(top.Y));
        var drawList = ImGui.GetBackgroundDrawList();
        drawList.PushTextureID(font.ContainerAtlas.TexID);
        drawList.AddText(font, font.FontSize, position + new Vector2(font.FontSize / 13f), Shadow, text);
        drawList.AddText(font, font.FontSize, position, color, text);
        drawList.PopTextureID();
    }

    private void DrawBar(Vector2 top, float progress, uint color)
    {
        var start = new Vector2(top.X - BarWidth / 2f * scale, top.Y + font.FontSize + BarSpacing * scale);
        var drawList = ImGui.GetBackgroundDrawList();
        drawList.AddRectFilled(start, start + new Vector2(BarWidth, BarHeight) * scale, Shadow);
        drawList.AddRectFilled(start, start + new Vector2(BarWidth * progress, BarHeight) * scale, color);
    }
}
