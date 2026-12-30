using System.Numerics;
using RacingGame.Simulation.Progress;

namespace RacingGame.Hud;

/// <summary>What is visible while the car stands in the workshop. Does not allocate.</summary>
internal static class WorkshopScreen
{
    private const float Margin = 70f;

    public static void Draw(HudCanvas canvas, Career career)
    {
        canvas.DrawText(new Vector2(Margin, 60f), "WERKSTATT", size: 110f, HudColors.White, glow: 0.7f);
        Span<char> buffer = stackalloc char[24];
        canvas.DrawText(
            new Vector2(canvas.Width - Margin, 74f),
            new HudLine(buffer).AddMoney(career.Money.Saved).Text,
            size: 64f,
            HudColors.Green,
            alignment: 1f,
            glow: 0.5f);
        canvas.DrawText(
            new Vector2(Margin, HudCanvas.Height - 90f), "ENTER / A  RAUSFAHREN", size: 34f, HudColors.White);
    }
}
