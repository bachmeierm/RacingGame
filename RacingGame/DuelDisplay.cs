using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Races;

namespace RacingGame;

/// <summary>Shows points, distance and results of a duel at the top of the picture. Does not allocate.</summary>
internal sealed class DuelDisplay
{
    // In pixels of the built-in font, whose size must be a multiple of 13.
    private const float SmallFontSize = 26f;
    private const float LargeFontSize = 65f;

    private const float TopMargin = 24f;
    private const float LineSpacing = 6f;
    private const float Padding = 14f;
    private const float MinWidth = 420f;
    private const float TrendWidth = 320f;
    private const float TrendHeight = 8f;

    // How long the start signal stays visible in seconds.
    private const float StartSignalTime = 1f;

    private const uint White = 0xFFFFFFFF;
    private const uint Gray = 0xFFB0B0B0;
    private const uint Green = 0xFF60E070;
    private const uint Red = 0xFF5060FF;
    private const uint Yellow = 0xFF20C8FF;
    private const uint Background = 0xA0000000;

    private readonly float scale;
    private readonly ImFontPtr smallFont;
    private readonly ImFontPtr largeFont;

    private ImDrawListPtr drawList;
    private float centerX;
    private float nextY;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public DuelDisplay(float scale, Func<float, ImFontPtr> addFont)
    {
        this.scale = scale;
        smallFont = addFont(MathF.Round(SmallFontSize * scale));
        largeFont = addFont(MathF.Round(LargeFontSize * scale));
    }

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="duel">The duel to show.</param>
    /// <param name="remainingDistance">The distance from the player to the finish in meters.</param>
    /// <param name="isForQuarter">Whether a victory makes the quarter the player's.</param>
    public void Draw(Vector2 windowSize, Duel duel, float remainingDistance, bool isForQuarter)
    {
        drawList = ImGui.GetBackgroundDrawList();
        centerX = MathF.Round(windowSize.X / 2f);
        nextY = TopMargin * scale;

        switch (duel.Phase)
        {
            case DuelPhase.Countdown:
                DrawPanel(smallLines: 1);
                AddLine(smallFont, White, duel.IsPlayerChasing ? "RUNDE 1: BLEIB DRAN" : "RUNDE 2: HÄNG SIE AB");
                AddNumber(largeFont, Yellow, MathF.Ceiling(duel.Settings.CountdownTime - duel.PhaseTime), "");
                break;

            case DuelPhase.Racing:
                DrawRace(duel, remainingDistance);
                break;

            case DuelPhase.Intermission:
                DrawPanel(smallLines: 2);
                AddLine(smallFont, White, "RUNDE 1 VORBEI, DEINE PUNKTE");
                AddNumber(largeFont, Green, duel.Points, "");
                AddLine(smallFont, Gray, "Enter oder Start: Runde 2");
                break;

            case DuelPhase.Finished:
                DrawPanel(smallLines: isForQuarter && duel.HasWon ? 4 : 3);
                AddLine(largeFont, duel.HasWon ? Green : Red, duel.HasWon ? "GEWONNEN" : "VERLOREN");
                AddLine(smallFont, White, GetReason(duel));

                if (isForQuarter && duel.HasWon)
                {
                    AddLine(smallFont, Yellow, "DAS SÜD-VIERTEL GEHÖRT DIR!");
                }

                AddLine(smallFont, Gray, "Enter oder Start: neues Duell");
                AddLine(smallFont, Gray, "R oder Y: freie Fahrt");
                break;
        }
    }

    private static string GetReason(Duel duel) => (duel.Decision, duel.HasWon) switch
    {
        (DuelDecision.Points, true) => "Du hast deine Punkte ins Ziel gebracht.",
        (DuelDecision.Points, false) => "Deine Punkte sind aufgebraucht.",
        (DuelDecision.Passed, true) => "Du hast Mara überholt.",
        (DuelDecision.Passed, false) => "Mara hat dich überholt.",
        (DuelDecision.Fell, true) => "Mara ist abgestürzt.",
        (DuelDecision.Fell, false) => "Du bist abgestürzt.",
        (DuelDecision.LeftBehind, true) => "Du hast Mara abgehängt.",
        _ => "Mara hat dich abgehängt."
    };

    private void DrawRace(Duel duel, float remainingDistance)
    {
        var hasWarning = duel.PassedTime > 0f || duel.LeftBehindTime > 0f || duel.PhaseTime < StartSignalTime;
        DrawPanel(smallLines: hasWarning ? 2 : 1, hasTrend: true);
        AddNumber(largeFont, White, duel.Points, "");
        AddTrend(duel.PointsTrend);
        AddDistances(MathF.Max(duel.Gap, 0f), remainingDistance);

        if (duel.PassedTime > 0f)
        {
            var remaining = MathF.Ceiling(duel.Settings.PassingTime - duel.PassedTime);
            AddNumber(
                smallFont,
                duel.IsPlayerChasing ? Green : Red,
                remaining,
                duel.IsPlayerChasing ? " s vorne bleiben!" : " s, hol sie dir zurück!");
        }
        else if (duel.LeftBehindTime > 0f)
        {
            var remaining = MathF.Ceiling(duel.Settings.LeftBehindTime - duel.LeftBehindTime);
            AddNumber(
                smallFont,
                duel.IsPlayerChasing ? Red : Green,
                remaining,
                duel.IsPlayerChasing ? " s, du wirst abgehängt!" : " s, dann ist sie abgehängt!");
        }
        else if (duel.PhaseTime < StartSignalTime)
        {
            AddLine(smallFont, Yellow, "LOS!");
        }
    }

    private void DrawPanel(int smallLines, bool hasTrend = false)
    {
        var height = largeFont.FontSize + smallLines * (smallFont.FontSize + LineSpacing * scale) +
                     (hasTrend ? (TrendHeight + LineSpacing) * scale : 0f);
        var halfWidth = MathF.Max(MinWidth * scale, 41f * smallFont.FontSize * 7f / 13f) / 2f;
        var padding = Padding * scale;

        drawList.AddRectFilled(
            new Vector2(centerX - halfWidth - padding, nextY - padding),
            new Vector2(centerX + halfWidth + padding, nextY + height + padding),
            Background,
            padding / 2f);
    }

    /// <summary>A bar that grows to the right while points are won, and to the left while they are lost.</summary>
    private void AddTrend(float trend)
    {
        var halfWidth = TrendWidth / 2f * scale;
        var bottom = nextY + TrendHeight * scale;
        var end = centerX + halfWidth * trend;

        drawList.AddRectFilled(
            new Vector2(centerX - halfWidth, nextY), new Vector2(centerX + halfWidth, bottom), Background);
        drawList.AddRectFilled(
            new Vector2(MathF.Min(centerX, end), nextY),
            new Vector2(MathF.Max(centerX, end), bottom),
            trend > 0f ? Green : Red);
        nextY = bottom + LineSpacing * scale;
    }

    private void AddDistances(float gap, float remaining)
    {
        Span<char> text = stackalloc char[64];
        var length = 0;
        Append(text, ref length, "Abstand ");
        Append(text, ref length, gap);
        Append(text, ref length, " m   Ziel ");
        Append(text, ref length, remaining);
        Append(text, ref length, " m");
        AddLine(smallFont, Gray, text[..length]);
    }

    private void AddNumber(ImFontPtr font, uint color, float number, string suffix)
    {
        Span<char> text = stackalloc char[64];
        var length = 0;
        Append(text, ref length, number);
        Append(text, ref length, suffix);
        AddLine(font, color, text[..length]);
    }

    // String interpolation into a span allocates until the runtime has optimized it.
    private static void Append(Span<char> text, ref int length, float number)
    {
        number.TryFormat(text[length..], out var written, "F0");
        length += written;
    }

    private static void Append(Span<char> text, ref int length, string part)
    {
        part.CopyTo(text[length..]);
        length += part.Length;
    }

    private void AddLine(ImFontPtr font, uint color, ReadOnlySpan<char> text)
    {
        ImGui.PushFont(font);
        var width = ImGui.CalcTextSize(text).X;
        ImGui.PopFont();

        drawList.PushTextureID(font.ContainerAtlas.TexID);
        drawList.AddText(font, font.FontSize, new Vector2(MathF.Round(centerX - width / 2f), nextY), color, text);
        drawList.PopTextureID();
        nextY += font.FontSize + LineSpacing * scale;
    }
}
