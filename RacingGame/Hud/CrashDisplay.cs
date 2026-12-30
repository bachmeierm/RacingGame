using System.Numerics;
using RacingGame.Simulation.Crashes;

namespace RacingGame.Hud;

/// <summary>Shows how badly the car is damaged. Does not allocate.</summary>
internal sealed class CrashDisplay
{
    private const float Width = 190f;
    private const float Height = 9f;

    // From the lower right corner, left of the speedometer.
    private const float Right = 380f;
    private const float Bottom = 48f;

    // From this damage on, the next crashes can be the last ones.
    private const float HighDamage = 0.6f;

    private readonly HudMessage message = new(y: 300f, size: 84f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="crash">What to show.</param>
    public void Draw(HudCanvas canvas, PlayerCrash crash)
    {
        if (crash is { IsActive: true, IsWrecked: true })
        {
            message.Show("TOTALSCHADEN", HudColors.Red);
        }

        message.Draw(canvas);

        if (crash.Damage > 0f)
        {
            var corner = new Vector2(canvas.Width - Right - Width, HudCanvas.Height - Bottom);
            var color = crash.Damage < HighDamage ? HudColors.Amber : HudColors.Red;
            canvas.DrawText(corner - new Vector2(0f, 26f), "SCHADEN", size: 22f, HudColors.Gray);
            canvas.DrawBar(corner, new Vector2(Width, Height), crash.Damage, color);
        }
    }
}
