using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;

namespace RacingGame.Hud;

/// <summary>
/// Shows money and respect at the upper right and the next goal: the hideout as long as there is something to save,
/// otherwise zones or Mara. Does not allocate.
/// </summary>
internal sealed class ProgressDisplay
{
    private const float PanelWidth = 310f;
    private const float TitleHeight = 88f;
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
        var career = night.Career;
        var right = canvas.Width - Margin;
        var left = right - PanelWidth;
        var isUnsafe = career.Money.Tonight > 0;

        var showsBoss = !isUnsafe && boss is { IsWaiting: true };
        var lines = isUnsafe ? 2 : showsBoss ? 1 : 0;
        var height = TitleHeight + lines * LineHeight;
        canvas.DrawPanel(new Vector2(left, Margin), new Vector2(PanelWidth - 0.2f * height, height), HudColors.Cyan);
        canvas.DrawText(
            new Vector2(right - 20f, Margin + 7f),
            new HudLine(buffer).AddMoney(career.Money.Saved).Text,
            size: 44f,
            HudColors.White,
            alignment: 1f);
        canvas.DrawText(
            new Vector2(right - 20f, Margin + 54f),
            new HudLine(buffer).Add("RESPEKT ").Add(career.Respect.Saved).Text,
            size: 22f,
            HudColors.Gray,
            alignment: 1f);

        var line = new Vector2(right - 20f, Margin + TitleHeight);

        if (isUnsafe)
        {
            var tonight = new HudLine(buffer).Add("+ ").AddMoney(career.Money.Tonight).Add(" UNGESICHERT").Text;
            canvas.DrawText(line, tonight, TextSize, HudColors.Amber, alignment: 1f, glow: 0.5f);
            line.Y += LineHeight;
            DrawWay(canvas, line, "UNTERSCHLUPF ", night.Hideout.Pose.Position, HudColors.Green, player, buffer);
        }
        else if (showsBoss)
        {
            DrawBoss(canvas, line, boss!, player, buffer);
        }

        ShowMessage(night, buffer);
        message.Draw(canvas);
    }

    private void ShowMessage(Night night, Span<char> buffer)
    {
        var career = night.Career;

        if (night.Hideout.IsLocked)
        {
            message.Show("ERST DIE POLIZEI ABHÄNGEN", HudColors.Red);
        }
        else if (career.TakenZone is { } zone)
        {
            message.Show(new HudLine(buffer).Add(ZoneNames.Get(zone)).Add(" GEHÖRT DIR").Text, HudColors.Green);
        }
        else if (career.HasJustSaved)
        {
            message.Show("BEUTE GESICHERT", HudColors.Green);
        }
        else if (career.Money.HasNewGain)
        {
            message.Show(
                new HudLine(buffer).Add("+ ").AddMoney(career.Money.LastGain)
                    .Add("   RESPEKT + ").Add(career.Respect.LastGain).Text,
                HudColors.Amber);
        }
    }

    private static void DrawBoss(HudCanvas canvas, Vector2 right, Boss boss, in Pose player, Span<char> buffer)
    {
        var career = boss.Career;

        if (career.HasBeatenMara)
        {
            canvas.DrawText(right, "DEIN VIERTEL", TextSize, HudColors.Green, alignment: 1f, glow: 0.5f);
        }
        else if (career.IsMaraUnlocked)
        {
            DrawWay(canvas, right, "MARA ", boss.Position, HudColors.Magenta, player, buffer);
        }
        else
        {
            var text = new HudLine(buffer)
                .Add("ZONEN ").Add(career.OwnedZoneCount).Add(" / ").Add(career.Settings.MaraUnlockZones).Text;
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
