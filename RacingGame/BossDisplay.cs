using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Progress;

namespace RacingGame;

/// <summary>Shows next to Mara whether she accepts a duel. Does not allocate.</summary>
internal sealed class BossDisplay
{
    private const float FontSize = 26f;

    // Relative to the height of the window, where the sprint shows its message at another place of the map.
    private const float MessageHeight = 0.3f;

    private const uint Purple = 0xFFFF70D0;
    private const uint Red = 0xFF5060FF;

    private readonly HudText text;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public BossDisplay(float scale, Func<float, ImFontPtr> addFont) => text = new HudText(FontSize, scale, addFont);

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="boss">What to show.</param>
    /// <param name="isHunted">Whether the police hunts the player, so that no duel can start.</param>
    public void Draw(Vector2 windowSize, Boss boss, bool isHunted)
    {
        if (!boss.IsPlayerClose)
        {
            return;
        }

        var top = new Vector2(windowSize.X / 2f, windowSize.Y * MessageHeight);
        var respect = boss.Respect;

        if (!respect.IsMaraUnlocked)
        {
            Span<char> buffer = stackalloc char[48];
            text.DrawCentered(
                top, HudText.Write(buffer, "MARA: SICHERE ERST ", respect.Settings.MaraUnlock, " RESPEKT"), Red);
        }
        else if (isHunted)
        {
            text.DrawCentered(top, "MARA: HÄNG ERST DIE POLIZEI AB", Red);
        }
        else
        {
            text.DrawCentered(
                top,
                respect.HasBeatenMara ? "Enter oder Start: REVANCHE FÜR MARA" : "Enter oder Start: MARA HERAUSFORDERN",
                Purple);
        }
    }
}
