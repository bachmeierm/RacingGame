using RacingGame.Simulation.Traffic;

namespace RacingGame.Hud;

/// <summary>Tells the player that risky driving fills the boost. Does not allocate.</summary>
internal sealed class RiskDisplay
{
    private readonly HudMessage oncoming = new(y: 915f, size: 30f);
    private readonly HudMessage nearMiss = new(y: 865f, size: 34f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="risk">What the player risks.</param>
    public void Draw(HudCanvas canvas, RiskyDriving risk)
    {
        if (risk.IsOncoming)
        {
            oncoming.Show("GEGENVERKEHR", HudColors.Amber);
        }

        if (risk.HasNearMiss)
        {
            nearMiss.Show("KNAPP VORBEI!", HudColors.Cyan);
        }

        oncoming.Draw(canvas);
        nearMiss.Draw(canvas);
    }
}
