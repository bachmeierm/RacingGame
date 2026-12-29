using RacingGame.Simulation.Progress;

namespace RacingGame.Hud;

/// <summary>Shows next to Mara whether she accepts a duel. Does not allocate.</summary>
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
        else
        {
            message.Show(
                career.HasBeatenMara ? "ENTER ODER X: REVANCHE FÜR MARA" : "ENTER ODER X: MARA HERAUSFORDERN",
                HudColors.Magenta);
        }
    }
}
