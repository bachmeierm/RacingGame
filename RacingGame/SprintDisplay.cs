using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;

namespace RacingGame;

/// <summary>
/// Shows how to start a sprint, the place and the way to the next gate, and the result. Does not allocate.
/// </summary>
internal sealed class SprintDisplay
{
    private const float LargeFontSize = 65f;
    private const float SmallFontSize = 26f;

    private const float Margin = 24f;
    private const float LineSpacing = 1.3f;
    private const float ArrowSize = 0.45f;

    // Relative to the height of the window, below the messages about respect.
    private const float MessageHeight = 0.3f;

    // How long the start signal stays visible in seconds.
    private const float StartSignalTime = 1f;

    private const uint White = 0xFFFFFFFF;
    private const uint Green = 0xFF60E070;
    private const uint Red = 0xFF5060FF;
    private const uint Orange = 0xFF30A0FF;

    private readonly float scale;
    private readonly HudText largeText;
    private readonly HudText smallText;

    /// <param name="scale">Enlarges everything on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public SprintDisplay(float scale, Func<float, ImFontPtr> addFont)
    {
        this.scale = scale;
        largeText = new HudText(LargeFontSize, scale, addFont);
        smallText = new HudText(SmallFontSize, scale, addFont);
    }

    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="race">What to show.</param>
    /// <param name="player">The place and the direction of the player.</param>
    public void Draw(Vector2 windowSize, SprintRace race, in Pose player)
    {
        Span<char> buffer = stackalloc char[32];
        var message = new Vector2(windowSize.X / 2f, windowSize.Y * MessageHeight);

        switch (race.Current?.Phase)
        {
            case null when race.IsAtStart:
                smallText.DrawCentered(message, "Enter oder Start: SPRINT-RENNEN", Orange);
                break;

            case SprintPhase.Countdown:
                largeText.DrawCentered(message, HudText.Write(buffer, "", race.Current.Countdown), Orange);
                break;

            case SprintPhase.Racing:
                if (race.Current.PhaseTime < StartSignalTime)
                {
                    largeText.DrawCentered(message, "LOS!", Orange);
                }

                DrawRace(race.Course, race.Current, player, buffer);
                break;

            case SprintPhase.Finished:
                largeText.DrawCentered(
                    message, race.Current.HasWon ? "GEWONNEN" : "VERLOREN", race.Current.HasWon ? Green : Red);
                break;
        }
    }

    private void DrawRace(SprintCourse course, Sprint sprint, in Pose player, Span<char> buffer)
    {
        var left = new Vector2(Margin, Margin) * scale;
        var isFirst = sprint.Lead >= 0f;
        largeText.DrawLeft(left, isFirst ? "1. PLATZ" : "2. PLATZ", isFirst ? Green : Red);
        left.Y += largeText.Height * LineSpacing;

        var isLast = sprint.PlayerGate == course.Gates.Length - 1;
        smallText.DrawLeft(
            left,
            isLast ? "ZIEL" : HudText.Write(buffer, "NOCH ", course.Gates.Length - sprint.PlayerGate, " TORE"),
            White);
        left.Y += smallText.Height * LineSpacing;

        var gate = course.Gates[sprint.PlayerGate].Pose.Position;
        var size = smallText.Height * ArrowSize;
        HudArrow.Draw(left + new Vector2(size, smallText.Height / 2f), size, player, gate, Orange);
        smallText.DrawLeft(
            left + new Vector2(size * 3f, 0f),
            HudText.Write(buffer, "", (int)MathF.Round((gate - player.Position).Length()), " m"),
            White);
    }
}
