using RacingGame.Simulation.Crashes;

namespace RacingGame.Hud;

/// <summary>Tells the player how they have wrecked somebody. Does not allocate.</summary>
internal sealed class TakedownDisplay
{
    private readonly HudMessage message = new(y: 310f, size: 62f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="takedowns">What to show.</param>
    public void Draw(HudCanvas canvas, Takedowns takedowns)
    {
        if (takedowns.HasNew)
        {
            message.Show(GetText(takedowns.Last.Kind), HudColors.Amber);
        }

        message.Draw(canvas);
    }

    private static string GetText(TakedownKind kind) => kind switch
    {
        TakedownKind.TBone => "T-BONE TAKEDOWN",
        TakedownKind.Rear => "HECK-TAKEDOWN",
        TakedownKind.Grinding => "GRINDING TAKEDOWN",
        TakedownKind.TrafficCheck => "TRAFFIC CHECK TAKEDOWN",
        TakedownKind.Vertical => "VERTICAL TAKEDOWN",
        TakedownKind.PursuitBreaker => "PURSUIT BREAKER",
        _ => "TAKEDOWN"
    };
}
