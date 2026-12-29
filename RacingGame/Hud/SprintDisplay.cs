using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;

namespace RacingGame.Hud;

/// <summary>
/// Shows how to start a sprint, the place and the way to the next gate, and the result. Does not allocate.
/// </summary>
internal sealed class SprintDisplay
{
    private const float Margin = 30f;
    private const float PanelWidth = 250f;
    private const float PanelHeight = 118f;

    // How long the start signal stays visible in seconds.
    private const float StartSignalTime = 1f;

    private readonly HudMessage prompt = new(y: 330f, size: 32f);
    private readonly HudMessage signal = new(y: 310f, size: 100f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="race">What to show.</param>
    /// <param name="player">The place and the direction of the player.</param>
    public void Draw(HudCanvas canvas, SprintRace race, in Pose player)
    {
        Span<char> buffer = stackalloc char[32];

        switch (race.Current?.Phase)
        {
            case null when race.IsAtStart:
                prompt.Show("ENTER ODER START: SPRINT-RENNEN", HudColors.Orange);
                break;

            case SprintPhase.Countdown:
                signal.Show(new HudLine(buffer).Add(race.Current.Countdown).Text, HudColors.Orange);
                break;

            case SprintPhase.Racing:
                if (race.Current.PhaseTime < StartSignalTime)
                {
                    signal.Show("LOS!", HudColors.Green);
                }

                DrawRace(canvas, race.Course, race.Current, player, buffer);
                break;

            case SprintPhase.Finished:
                signal.Show(
                    race.Current.HasWon ? "GEWONNEN" : "VERLOREN",
                    race.Current.HasWon ? HudColors.Green : HudColors.Red);
                break;
        }

        prompt.Draw(canvas);
        signal.Draw(canvas);
    }

    private static void DrawRace(
        HudCanvas canvas, SprintCourse course, Sprint sprint, in Pose player, Span<char> buffer)
    {
        var isFirst = sprint.Lead >= 0f;
        var color = isFirst ? HudColors.Green : HudColors.Red;
        var left = new Vector2(Margin, Margin);
        canvas.DrawPanel(left, new Vector2(PanelWidth, PanelHeight), color);

        canvas.DrawText(left + new Vector2(34f, -2f), isFirst ? "1" : "2", size: 84f, color, glow: 0.7f);
        canvas.DrawText(left + new Vector2(94f, 34f), "/ 2", size: 34f, HudColors.Gray);

        var isLast = sprint.PlayerGate == course.Gates.Length - 1;
        canvas.DrawText(
            left + new Vector2(PanelWidth - 4f, 14f),
            isLast ? "ZIEL" : new HudLine(buffer).Add(course.Gates.Length - sprint.PlayerGate).Add(" TORE").Text,
            size: 22f,
            HudColors.White,
            alignment: 1f);

        var gate = course.Gates[sprint.PlayerGate].Pose.Position;
        canvas.DrawArrow(left + new Vector2(34f, 96f), size: 12f, player, gate, HudColors.Orange);
        canvas.DrawText(
            left + new Vector2(58f, 81f),
            new HudLine(buffer).Add((gate - player.Position).Length()).Add(" M").Text,
            size: 26f,
            HudColors.White);
    }
}
