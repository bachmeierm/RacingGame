using System.Numerics;
using RacingGame.Simulation.Navigation;

namespace RacingGame.Hud;

/// <summary>Shows the name of the current street at the lower left. Does not allocate.</summary>
internal sealed class StreetDisplay
{
    private const float Margin = 36f;
    private const float Size = 30f;
    private const float PanelHeight = 40f;
    private const float Padding = 20f;

    // A name has to stay this long in seconds, so that crossing a street does not show its name.
    private const float SettlingTime = 0.35f;

    // How fast a new name slides in, and from how far.
    private const float SlideRate = 12f;
    private const float SlideDistance = 60f;

    private string shownName = "";
    private float waitingTime;
    private float age;

    /// <param name="canvas">Where to draw.</param>
    /// <param name="location">Where the player is.</param>
    public void Draw(HudCanvas canvas, PlayerLocation location)
    {
        waitingTime = location.StreetName == shownName ? 0f : waitingTime + canvas.DeltaTime;
        age += canvas.DeltaTime;

        if (waitingTime > SettlingTime)
        {
            shownName = location.StreetName;
            waitingTime = 0f;
            age = 0f;
        }

        if (shownName.Length == 0)
        {
            return;
        }

        var hidden = MathF.Exp(-age * SlideRate);
        var width = canvas.GetTextWidth(shownName, Size) + Padding * 2f;
        var position = new Vector2(Margin - hidden * SlideDistance, HudCanvas.Height - Margin - PanelHeight);
        canvas.DrawPanel(position, new Vector2(width, PanelHeight), HudColors.Cyan, opacity: 1f - hidden);
        canvas.DrawText(
            position + new Vector2(Padding, 0f), shownName, Size, HudColors.WithOpacity(HudColors.White, 1f - hidden));
    }
}
