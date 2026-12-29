using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Police;

namespace RacingGame;

/// <summary>Shows at the top of the picture whether the police is after the player. Does not allocate.</summary>
internal sealed class PursuitDisplay
{
    // In pixels of the built-in font, whose size must be a multiple of 13.
    private const float FontSize = 39f;
    private const float SmallFontSize = 26f;

    private const float TopMargin = 24f;
    private const float BarWidth = 320f;
    private const float BarHeight = 10f;
    private const float BarSpacing = 8f;

    private const uint Red = 0xFF5060FF;
    private const uint Yellow = 0xFF20C8FF;
    private const uint Green = 0xFF60E070;
    private const uint Shadow = 0xC0000000;

    private readonly float scale;
    private readonly HudText largeText;
    private readonly HudText smallText;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public PursuitDisplay(float scale, Func<float, ImFontPtr> addFont)
    {
        this.scale = scale;
        largeText = new HudText(FontSize, scale, addFont);
        smallText = new HudText(SmallFontSize, scale, addFont);
    }

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="police">What to show.</param>
    public void Draw(Vector2 windowSize, PoliceForce police)
    {
        var pursuit = police.Pursuit;
        var top = new Vector2(windowSize.X / 2f, TopMargin * scale);

        if (pursuit.State == PursuitState.None)
        {
            if (police.HasNewResult)
            {
                var isCaught = police.LastResult == PursuitEvent.Caught;
                largeText.DrawCentered(top, isCaught ? "GEFASST" : "ENTKOMMEN", isCaught ? Red : Green);
            }

            return;
        }

        var isChase = pursuit.State == PursuitState.Chase;
        largeText.DrawCentered(top, isChase ? "VERFOLGUNG" : "SIE SUCHEN DICH", isChase ? Red : Yellow);

        top.Y += largeText.Height + BarSpacing * scale;
        DrawHeat(top, police.Heat);
        top.Y += smallText.Height + BarSpacing * scale;

        if (pursuit.CaughtProgress > 0f)
        {
            DrawBar(top, pursuit.CaughtProgress, Red);
        }
        else if (pursuit.EscapeProgress > 0f)
        {
            DrawBar(top, pursuit.EscapeProgress, Green);
        }

        top.Y += (BarHeight + BarSpacing) * scale;

        if (police.HasNewRoadBlock)
        {
            smallText.DrawCentered(top, "FUNK: STRASSENSPERRE VORAUS", Yellow);
        }
        else if (police.HasNewWreck)
        {
            smallText.DrawCentered(top, "STREIFENWAGEN ZERSTÖRT", Green);
        }
        else if (police.HasFlatTires)
        {
            smallText.DrawCentered(top, "REIFEN PLATT", Red);
        }
    }

    /// <summary>One box for each level. The next one fills up.</summary>
    private void DrawHeat(Vector2 top, Heat heat)
    {
        const string title = "HEAT";
        var textWidth = smallText.GetWidth(title);

        var size = smallText.Height * 0.7f;
        var step = size * 1.4f;
        var left = top.X - (textWidth + step * (Heat.MaxLevel + 0.5f)) / 2f;
        smallText.DrawCentered(new Vector2(left + textWidth / 2f, top.Y), title, Yellow);

        var drawList = ImGui.GetBackgroundDrawList();

        for (var i = 0; i < Heat.MaxLevel; i++)
        {
            var start = new Vector2(left + textWidth + step * (i + 0.5f), top.Y + (smallText.Height - size) / 2f);
            var filled = i < heat.Level ? 1f : i == heat.Level ? heat.Progress : 0f;
            drawList.AddRectFilled(start, start + new Vector2(size), Shadow);
            drawList.AddRectFilled(
                start + new Vector2(0f, size * (1f - filled)),
                start + new Vector2(size),
                i < heat.Level ? Red : Yellow);
        }
    }

    private void DrawBar(Vector2 top, float progress, uint color)
    {
        var start = new Vector2(top.X - BarWidth / 2f * scale, top.Y);
        var drawList = ImGui.GetBackgroundDrawList();
        drawList.AddRectFilled(start, start + new Vector2(BarWidth, BarHeight) * scale, Shadow);
        drawList.AddRectFilled(start, start + new Vector2(BarWidth * progress, BarHeight) * scale, color);
    }
}
