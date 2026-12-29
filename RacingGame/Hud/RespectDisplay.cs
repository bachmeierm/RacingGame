using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;

namespace RacingGame.Hud;

/// <summary>
/// Shows the respect at the upper right and the next goal: the hideout as long as there is something to save, otherwise
/// Mara. Does not allocate.
/// </summary>
internal sealed class RespectDisplay
{
    private const float PanelWidth = 310f;
    private const float TitleHeight = 60f;
    private const float Margin = 30f;
    private const float LineHeight = 34f;
    private const float TextSize = 24f;

    private readonly HudMessage message = new(y: 250f, size: 34f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="night">What to show.</param>
    /// <param name="boss">The next goal, or null if there is none.</param>
    /// <param name="player">The place and the direction of the player.</param>
    public void Draw(HudCanvas canvas, Night night, Boss? boss, in Pose player)
    {
        Span<char> buffer = stackalloc char[48];
        var respect = night.Respect;
        var right = canvas.Width - Margin;
        var left = right - PanelWidth;

        var lines = respect.Tonight > 0 ? 2 : boss != null ? 1 : 0;
        var height = TitleHeight + lines * LineHeight;
        canvas.DrawPanel(new Vector2(left, Margin), new Vector2(PanelWidth - 0.2f * height, height), HudColors.Cyan);
        canvas.DrawText(new Vector2(left + 28f, Margin + 19f), "RESPEKT", size: 22f, HudColors.Gray);
        canvas.DrawText(
            new Vector2(right - 20f, Margin + 7f),
            new HudLine(buffer).Add(respect.Saved).Text,
            size: 44f,
            HudColors.White,
            alignment: 1f);

        var line = new Vector2(right - 20f, Margin + TitleHeight);

        if (respect.Tonight > 0)
        {
            var tonight = new HudLine(buffer).Add("+").Add(respect.Tonight).Add(" UNGESICHERT").Text;
            canvas.DrawText(line, tonight, TextSize, HudColors.Amber, alignment: 1f, glow: 0.5f);
            line.Y += LineHeight;
            DrawWay(canvas, line, "UNTERSCHLUPF ", night.Hideout.Pose.Position, HudColors.Green, player, buffer);
        }
        else if (boss != null)
        {
            DrawBoss(canvas, line, boss, player, buffer);
        }

        ShowMessage(night, buffer);
        message.Draw(canvas);
    }

    private void ShowMessage(Night night, Span<char> buffer)
    {
        if (night.IsHideoutLocked)
        {
            message.Show("ERST DIE POLIZEI ABHÄNGEN", HudColors.Red);
        }
        else if (night.Respect.HasJustSaved)
        {
            message.Show("RESPEKT GESICHERT", HudColors.Green);
        }
        else if (night.Respect.HasNewGain)
        {
            message.Show(new HudLine(buffer).Add("RESPEKT +").Add(night.Respect.LastGain).Text, HudColors.Amber);
        }
    }

    private static void DrawBoss(HudCanvas canvas, Vector2 right, Boss boss, in Pose player, Span<char> buffer)
    {
        var respect = boss.Respect;

        if (respect.HasBeatenMara)
        {
            canvas.DrawText(right, "DEIN VIERTEL", TextSize, HudColors.Green, alignment: 1f, glow: 0.5f);
        }
        else if (respect.IsMaraUnlocked)
        {
            DrawWay(canvas, right, "MARA ", boss.Position, HudColors.Magenta, player, buffer);
        }
        else
        {
            var text = new HudLine(buffer).Add("MARA AB ").Add(respect.Settings.MaraUnlock).Text;
            canvas.DrawText(right, text, TextSize, HudColors.Gray, alignment: 1f);
        }
    }

    /// <summary>Draws the distance to a place and an arrow that points there, seen from the player.</summary>
    private static void DrawWay(
        HudCanvas canvas,
        Vector2 right,
        string name,
        WorldPosition target,
        uint color,
        in Pose player,
        Span<char> buffer)
    {
        const float arrowSize = 12f;
        var text = new HudLine(buffer).Add(name).Add((target - player.Position).Length()).Add(" M").Text;
        canvas.DrawText(right - new Vector2(arrowSize * 3f, 0f), text, TextSize, HudColors.White, alignment: 1f);
        canvas.DrawArrow(right + new Vector2(-arrowSize, TextSize * 0.55f), arrowSize, player, target, color);
    }
}
