using System.Numerics;
using RacingGame.Simulation.Races;

namespace RacingGame.Hud;

/// <summary>Shows points, distance and results of a duel at the top of the picture. Does not allocate.</summary>
internal sealed class DuelDisplay
{
    private const float Top = 26f;
    private const float PanelWidth = 640f;
    private const float Padding = 12f;
    private const float SmallSize = 28f;
    private const float LargeSize = 72f;
    private const float LineSpacing = 5f;
    private const float TrendHeight = 9f;

    // How long the start signal stays visible in seconds.
    private const float StartSignalTime = 1f;

    private readonly HudMessage signal = new(y: 310f, size: 100f);
    private readonly HudMessage warning = new(y: 200f, size: 34f);

    private HudCanvas canvas = null!;
    private float nextY;

    /// <param name="target">Where to draw.</param>
    /// <param name="duel">The duel to show, or null to let the last messages disappear.</param>
    /// <param name="remainingDistance">The distance from the player to the finish in meters.</param>
    /// <param name="isForQuarter">Whether a victory makes the quarter the player's.</param>
    public void Draw(HudCanvas target, Duel? duel, float remainingDistance, bool isForQuarter)
    {
        canvas = target;
        nextY = Top;

        switch (duel?.Phase)
        {
            case DuelPhase.Countdown:
                DrawCountdown(duel);
                break;

            case DuelPhase.Racing:
                DrawRace(duel, remainingDistance);
                break;

            case DuelPhase.Intermission:
                DrawPanel(smallLines: 2, HudColors.Green);
                AddLine(SmallSize, HudColors.White, "RUNDE 1 VORBEI, DEINE PUNKTE");
                AddNumber(HudColors.Green, duel.Points);
                AddLine(SmallSize, HudColors.Gray, "ENTER ODER START: RUNDE 2");
                break;

            case DuelPhase.Finished:
                DrawResult(duel, isForQuarter);
                break;
        }

        signal.Draw(canvas);
        warning.Draw(canvas);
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
    private void DrawCountdown(Duel duel)
    {
        Span<char> buffer = stackalloc char[8];
        var round = duel.IsPlayerChasing ? "RUNDE 1: BLEIB DRAN" : "RUNDE 2: HÄNG SIE AB";
        warning.Show(round, HudColors.White);
        signal.Show(
            new HudLine(buffer).Add(MathF.Ceiling(duel.Settings.CountdownTime - duel.PhaseTime)).Text,
            HudColors.Magenta);
    }

    private void DrawResult(Duel duel, bool isForQuarter)
    {
        var color = duel.HasWon ? HudColors.Green : HudColors.Red;
        DrawPanel(smallLines: isForQuarter && duel.HasWon ? 4 : 3, color);
        AddLine(LargeSize, color, duel.HasWon ? "GEWONNEN" : "VERLOREN", glow: 0.8f);
        AddLine(SmallSize, HudColors.White, GetReason(duel));

        if (isForQuarter && duel.HasWon)
        {
            AddLine(SmallSize, HudColors.Amber, "DAS SÜD-VIERTEL GEHÖRT DIR!", glow: 0.6f);
        }

        AddLine(SmallSize, HudColors.Gray, "ENTER ODER START: NEUES DUELL");
        AddLine(SmallSize, HudColors.Gray, "R ODER Y: FREIE FAHRT");
    }

    private void DrawRace(Duel duel, float remainingDistance)
    {
        DrawPanel(smallLines: 1, HudColors.Magenta, hasTrend: true);
        AddNumber(HudColors.White, duel.Points);
        AddTrend(duel.PointsTrend);
        AddDistances(MathF.Max(duel.Gap, 0f), remainingDistance);

        if (duel.PassedTime > 0f)
        {
            ShowWarning(
                duel.Settings.PassingTime - duel.PassedTime,
                duel.IsPlayerChasing ? " S VORNE BLEIBEN!" : " S, HOL SIE DIR ZURÜCK!",
                isGood: duel.IsPlayerChasing);
        }
        else if (duel.LeftBehindTime > 0f)
        {
            ShowWarning(
                duel.Settings.LeftBehindTime - duel.LeftBehindTime,
                duel.IsPlayerChasing ? " S, DU WIRST ABGEHÄNGT!" : " S, DANN IST SIE ABGEHÄNGT!",
                isGood: !duel.IsPlayerChasing);
        }

        if (duel.PhaseTime < StartSignalTime)
        {
            signal.Show("LOS!", HudColors.Green);
        }
    }

    private void ShowWarning(float remainingTime, string text, bool isGood)
    {
        Span<char> buffer = stackalloc char[48];
        warning.Show(
            new HudLine(buffer).Add(MathF.Ceiling(remainingTime)).Add(text).Text,
            isGood ? HudColors.Green : HudColors.Red);
    }

    private void DrawPanel(int smallLines, uint accent, bool hasTrend = false)
    {
        var height = LargeSize + smallLines * (SmallSize + LineSpacing) + (hasTrend ? TrendHeight + LineSpacing : 0f);
        canvas.DrawPanel(
            new Vector2((canvas.Width - PanelWidth) / 2f, nextY - Padding / 2f),
            new Vector2(PanelWidth, height + Padding * 2f),
            accent);
    }

    /// <summary>A bar that grows to the right while points are won, and to the left while they are lost.</summary>
    private void AddTrend(float trend)
    {
        const float halfWidth = 200f;
        var center = new Vector2(canvas.Width / 2f, nextY);
        canvas.DrawBar(center - new Vector2(halfWidth, 0f), new Vector2(halfWidth * 2f, TrendHeight), 0f, 0u);

        var width = halfWidth * MathF.Abs(trend);
        canvas.DrawBar(
            center - new Vector2(trend < 0f ? width : 0f, 0f),
            new Vector2(width, TrendHeight),
            share: 1f,
            trend > 0f ? HudColors.Green : HudColors.Red);
        nextY += TrendHeight + LineSpacing;
    }

    private void AddDistances(float gap, float remaining)
    {
        Span<char> buffer = stackalloc char[64];
        AddLine(
            SmallSize,
            HudColors.Gray,
            new HudLine(buffer).Add("ABSTAND ").Add(gap).Add(" M   ZIEL ").Add(remaining).Add(" M").Text);
    }

    private void AddNumber(uint color, float number)
    {
        Span<char> buffer = stackalloc char[16];
        AddLine(LargeSize, color, new HudLine(buffer).Add(number).Text, glow: 0.6f);
    }

    private void AddLine(float size, uint color, ReadOnlySpan<char> text, float glow = 0f)
    {
        canvas.DrawText(new Vector2(canvas.Width / 2f, nextY), text, size, color, alignment: 0.5f, glow);
        nextY += size + LineSpacing;
    }
}
