using System.Numerics;
using RacingGame.Simulation.Police;

namespace RacingGame.Hud;

/// <summary>Shows at the top of the picture whether the police is after the player. Does not allocate.</summary>
internal sealed class PursuitDisplay
{
    private const float Top = 26f;
    private const float PanelWidth = 430f;
    private const float PanelHeight = 74f;
    private const float HeatWidth = 44f;
    private const float HeatHeight = 14f;

    // How often the lights change between red and blue in a second.
    private const float FlashRate = 3f;

    private readonly HudMessage result = new(y: 34f, size: 56f);
    private readonly HudMessage report = new(y: 128f, size: 28f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="police">What to show.</param>
    public void Draw(HudCanvas canvas, PoliceForce police)
    {
        var pursuit = police.Pursuit;

        if (pursuit.State != PursuitState.None)
        {
            DrawPursuit(canvas, police);
        }
        else if (police.HasNewResult)
        {
            var isCaught = police.LastResult == PursuitEvent.Caught;
            result.Show(isCaught ? "GEFASST" : "ENTKOMMEN", isCaught ? HudColors.Red : HudColors.Green);
        }

        if (pursuit.State != PursuitState.None && police.HasNewRoadBlock)
        {
            report.Show("FUNK: STRASSENSPERRE VORAUS", HudColors.Amber);
        }
        else if (pursuit.State != PursuitState.None && police.HasNewWreck)
        {
            report.Show("STREIFENWAGEN ZERSTÖRT", HudColors.Green);
        }
        else if (pursuit.State != PursuitState.None && police.HasFlatTires)
        {
            report.Show("REIFEN PLATT", HudColors.Red);
        }

        result.Draw(canvas);
        report.Draw(canvas);
    }

    private static void DrawPursuit(HudCanvas canvas, PoliceForce police)
    {
        var pursuit = police.Pursuit;
        var isChase = pursuit.State == PursuitState.Chase;
        var isRed = canvas.Time * FlashRate % 1f < 0.5f;
        var flash = isRed ? HudColors.Red : HudColors.Blue;
        var left = new Vector2((canvas.Width - PanelWidth) / 2f, Top);
        canvas.DrawPanel(left, new Vector2(PanelWidth, PanelHeight), isChase ? flash : HudColors.Amber);

        canvas.DrawText(
            new Vector2(canvas.Width / 2f, Top + 4f),
            isChase ? "VERFOLGUNG" : pursuit.IsHidden ? "VERSTECKT" : "SIE SUCHEN DICH",
            size: 40f,
            isChase ? HudColors.White : HudColors.Amber,
            alignment: 0.5f,
            glow: isChase ? 0.8f : 0.4f);

        DrawHeat(canvas, police.Heat);

        var bar = left + new Vector2(0f, PanelHeight + 5f);
        var size = new Vector2(PanelWidth, 7f);

        if (pursuit.CaughtProgress > 0f)
        {
            canvas.DrawBar(bar, size, pursuit.CaughtProgress, HudColors.Red);
        }
        else if (pursuit.EscapeProgress > 0f)
        {
            canvas.DrawBar(bar, size, pursuit.EscapeProgress, HudColors.Green);
        }
    }

    /// <summary>One light for each level. The next one fills up.</summary>
    private static void DrawHeat(HudCanvas canvas, Heat heat)
    {
        const float step = HeatWidth + 8f;
        const float textWidth = 62f;
        var left = canvas.Width / 2f - (textWidth + step * Heat.MaxLevel) / 2f;
        canvas.DrawText(new Vector2(left, Top + 45f), "HEAT", size: 22f, HudColors.Gray);

        for (var i = 0; i < Heat.MaxLevel; i++)
        {
            var filled = i < heat.Level ? 1f : i == heat.Level ? heat.Progress : 0f;
            canvas.DrawBar(
                new Vector2(left + textWidth + step * i, Top + 51f),
                new Vector2(HeatWidth, HeatHeight),
                filled,
                i < heat.Level ? HudColors.Mix(HudColors.Amber, HudColors.Red, i / 3f) : HudColors.Gray);
        }
    }
}
