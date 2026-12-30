using RacingGame.Simulation.Crashes;

namespace RacingGame.Hud;

/// <summary>Tells the player how they have wrecked somebody. Does not allocate.</summary>
internal sealed class TakedownDisplay
{
    private readonly HudMessage title = new(y: 120f, size: 100f);
    private readonly HudMessage kind = new(y: 310f, size: 50f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="takedowns">What to show.</param>
    /// <param name="isWatching">Whether the camera shows the wreck, so that there is room for a large text.</param>
    public void Draw(HudCanvas canvas, Takedowns takedowns, bool isWatching)
    {
        if (takedowns.HasNew)
        {
            if (isWatching)
            {
                title.Show("TAKEDOWN!", HudColors.Amber);
            }

            if (!isWatching || takedowns.Last.Kind != TakedownKind.Simple)
            {
                kind.Show(GetText(takedowns.Last.Kind), HudColors.Amber);
            }
        }

        title.Draw(canvas);
        kind.Draw(canvas);
    }

    private static string GetText(TakedownKind kind) => kind switch
    {
        TakedownKind.TBone => "T-BONE",
        TakedownKind.Rear => "VON HINTEN",
        TakedownKind.Grinding => "GRINDING",
        TakedownKind.TrafficCheck => "TRAFFIC CHECK",
        TakedownKind.Vertical => "VERTICAL",
        TakedownKind.PursuitBreaker => "PURSUIT BREAKER",
        _ => "TAKEDOWN"
    };
}
