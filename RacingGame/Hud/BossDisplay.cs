using System.Numerics;
using RacingGame.Simulation.Progress;

namespace RacingGame.Hud;

/// <summary>
/// Shows next to Mara whether she accepts a duel. Her race in the city is offered like all others. Does not allocate.
/// </summary>
internal sealed class BossDisplay
{
    // Where the sprint shows its message at another place of the map.
    private readonly HudMessage message = new(y: 330f, size: 32f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="boss">What to show.</param>
    /// <param name="isHunted">Whether the police hunts the player, so that no duel can start.</param>
    public void Draw(HudCanvas canvas, Boss boss, bool isHunted)
    {
        if (boss.IsPlayerClose)
        {
            Show(boss.Career, isHunted);
        }

        message.Draw(canvas);
    }

    /// <summary>Shows only her name once she stands in front of the player.</summary>
    public static void DrawEntrance(HudCanvas canvas, BossEntrance entrance)
    {
        var age = entrance.Time - BossEntrance.StopTime;

        if (age > 0f)
        {
            // It flies in from the left.
            var corner = new Vector2(70f - 900f * MathF.Exp(-12f * age), 800f);
            canvas.DrawPanel(corner, new Vector2(620f, 182f), HudColors.Magenta);
            canvas.DrawText(corner + new Vector2(58f, 8f), "MARA", size: 124f, HudColors.White, glow: 0.8f);
            canvas.DrawText(
                corner + new Vector2(44f, 134f), "KÖNIGIN DES CANYONS", size: 32f, HudColors.Magenta, glow: 0.6f);
        }

        canvas.DrawText(
            new Vector2(canvas.Width - 60f, 950f),
            "ENTER ODER X: ÜBERSPRINGEN",
            size: 26f,
            HudColors.Gray,
            alignment: 1f);
    }

    private void Show(Career career, bool isHunted)
    {
        if (!career.IsMaraUnlocked)
        {
            Span<char> buffer = stackalloc char[48];
            message.Show(
                new HudLine(buffer).Add("MARA: ÜBERNIMM ERST ").Add(career.Settings.MaraUnlockZones).Add(" ZONEN").Text,
                HudColors.Red);
        }
        else if (isHunted)
        {
            message.Show("MARA: HÄNG ERST DIE POLIZEI AB", HudColors.Red);
        }
        else if (career.IsDuelUnlocked)
        {
            message.Show(
                career.HasBeatenMara ? "ENTER ODER X: REVANCHE FÜR MARA" : "ENTER ODER X: MARA HERAUSFORDERN",
                HudColors.Magenta);
        }
    }
}
