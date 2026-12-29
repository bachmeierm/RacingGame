using System.Numerics;
using ImGuiNET;

namespace RacingGame.Hud;

/// <summary>Covers the picture in black when the player was moved to another place, and shows it again.</summary>
internal sealed class Fade
{
    // In seconds. The picture stays black for the first part.
    private const float Duration = 0.9f;
    private const float FadingTime = 0.6f;

    private float remainingTime;

    public void Start() => remainingTime = Duration;

    /// <summary>Must be called before everything that stays visible.</summary>
    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    public void Draw(Vector2 windowSize, float deltaTime)
    {
        if (remainingTime <= 0f)
        {
            return;
        }

        var opacity = MathF.Min(remainingTime / FadingTime, 1f);
        ImGui.GetBackgroundDrawList().AddRectFilled(Vector2.Zero, windowSize, (uint)(opacity * 255f) << 24);
        remainingTime -= deltaTime;
    }
}
