using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;

namespace RacingGame;

/// <summary>
/// Shows the respect at the upper right and the next goal: the hideout as long as there is something to save, otherwise
/// Mara. Does not allocate.
/// </summary>
internal sealed class RespectDisplay
{
    // In pixels of the built-in font, whose size must be a multiple of 13.
    private const float FontSize = 26f;

    private const float Margin = 24f;
    private const float LineSpacing = 1.3f;
    private const float ArrowSize = 0.45f;

    // The message in the middle, relative to the height of the window.
    private const float MessageHeight = 0.24f;

    private const uint White = 0xFFFFFFFF;
    private const uint Gray = 0xFFB0B0B0;
    private const uint Yellow = 0xFF20C8FF;
    private const uint Green = 0xFF60E070;
    private const uint Red = 0xFF5060FF;
    private const uint Purple = 0xFFFF70D0;

    private readonly float scale;
    private readonly HudText text;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public RespectDisplay(float scale, Func<float, ImFontPtr> addFont)
    {
        this.scale = scale;
        text = new HudText(FontSize, scale, addFont);
    }

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="night">What to show.</param>
    /// <param name="boss">The next goal, or null if there is none.</param>
    /// <param name="player">The place and the direction of the player.</param>
    public void Draw(Vector2 windowSize, Night night, Boss? boss, in Pose player)
    {
        var respect = night.Respect;
        var right = new Vector2(windowSize.X - Margin * scale, Margin * scale);

        Span<char> buffer = stackalloc char[48];
        text.DrawRight(right, HudText.Write(buffer, "RESPEKT ", respect.Saved), White);
        right.Y += text.Height * LineSpacing;

        if (respect.Tonight > 0)
        {
            text.DrawRight(right, HudText.Write(buffer, "UNGESICHERT ", respect.Tonight), Yellow);
            right.Y += text.Height * LineSpacing;
            DrawWay(right, "UNTERSCHLUPF ", night.Hideout.Pose.Position, Green, player, buffer);
        }
        else if (boss != null)
        {
            DrawBoss(right, boss, player, buffer);
        }

        DrawMessage(new Vector2(windowSize.X / 2f, windowSize.Y * MessageHeight), night, buffer);
    }

    private void DrawMessage(Vector2 center, Night night, Span<char> buffer)
    {
        if (night.IsHideoutLocked)
        {
            text.DrawCentered(center, "ERST DIE POLIZEI ABHÄNGEN", Red);
        }
        else if (night.Respect.HasJustSaved)
        {
            text.DrawCentered(center, "RESPEKT GESICHERT", Green);
        }
        else if (night.Respect.HasNewGain)
        {
            text.DrawCentered(center, HudText.Write(buffer, "RESPEKT +", night.Respect.LastGain), Yellow);
        }
    }

    private void DrawBoss(Vector2 right, Boss boss, in Pose player, Span<char> buffer)
    {
        var respect = boss.Respect;

        if (respect.HasBeatenMara)
        {
            text.DrawRight(right, "DEIN VIERTEL", Green);
        }
        else if (respect.IsMaraUnlocked)
        {
            DrawWay(right, "MARA ", boss.Position, Purple, player, buffer);
        }
        else
        {
            text.DrawRight(right, HudText.Write(buffer, "MARA AB ", respect.Settings.MaraUnlock), Gray);
        }
    }

    /// <summary>Draws the distance to a place and an arrow that points there, seen from the player.</summary>
    private void DrawWay(
        Vector2 right, string name, WorldPosition target, uint color, in Pose player, Span<char> buffer)
    {
        var distance = HudText.Write(buffer, name, (int)MathF.Round((target - player.Position).Length()), " m");
        var size = text.Height * ArrowSize;
        text.DrawRight(right - new Vector2(size * 3f, 0f), distance, Gray);

        HudArrow.Draw(right + new Vector2(-size, text.Height / 2f), size, player, target, color);
    }
}
