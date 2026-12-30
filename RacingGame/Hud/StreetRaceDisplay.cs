using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;

namespace RacingGame.Hud;

/// <summary>
/// Shows which race starts here, how the current one is going, the way to the next gate, and the result. Does not
/// allocate.
/// </summary>
internal sealed class StreetRaceDisplay
{
    private const float Margin = 30f;
    private const float PanelWidth = 270f;
    private const float PanelHeight = 118f;
    private const float OfferWidth = 560f;

    // How long the start signal stays visible in seconds.
    private const float StartSignalTime = 1f;

    // The clock turns red when only this many seconds are left.
    private const float HurryTime = 10f;

    private readonly HudMessage signal = new(y: 310f, size: 100f);
    private readonly HudMessage reason = new(y: 450f, size: 34f);
    private readonly HudMessage unlock = new(y: 520f, size: 40f);
    private readonly HudMessage series = new(y: 200f, size: 48f);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="races">What to show.</param>
    /// <param name="player">The place and the direction of the player.</param>
    /// <param name="canStart">Whether an offered race can start now.</param>
    /// <param name="career">Knows the prizes and the owners of the zones, or null without prizes.</param>
    public void Draw(HudCanvas canvas, StreetRaces races, in Pose player, bool canStart, Career? career)
    {
        Span<char> buffer = stackalloc char[48];

        if (races.Current is not { } race)
        {
            if (canStart && races.OfferedEvent is { } offered)
            {
                DrawOffer(canvas, offered, career, buffer);
            }
        }
        else if (race.Phase == StreetRacePhase.Countdown)
        {
            signal.Show(new HudLine(buffer).Add(race.Countdown).Text, HudColors.Orange);
        }
        else if (race.Phase == StreetRacePhase.Racing)
        {
            if (race.PhaseTime < StartSignalTime)
            {
                signal.Show("LOS!", HudColors.Green);
            }

            DrawRace(canvas, races.CurrentEvent!.Plan, race, player, buffer);
        }
        else
        {
            DrawResult(races.CurrentEvent!.Plan, race, buffer);
        }

        if (career?.UnlockedPart is { } part)
        {
            unlock.Show(
                new HudLine(buffer).Add(TuningNames.Get(part))
                    .Add(" STUFE ").Add(career.GetUnlockedStage(part)).Add(" FREI").Text,
                HudColors.Cyan);
        }

        unlock.Draw(canvas);
        series.Draw(canvas);
        signal.Draw(canvas);
        reason.Draw(canvas);
    }

    /// <summary>Shows only the title of the race.</summary>
    public static void DrawIntro(HudCanvas canvas, StreetRacePlan plan)
    {
        var color = MapMarkers.GetColor(plan);
        var corner = new Vector2(70f, 850f);
        canvas.DrawPanel(corner, new Vector2(620f, 132f), color);
        canvas.DrawText(corner + new Vector2(48f, 14f), GetName(plan.Kind), size: 32f, color, glow: 0.6f);
        canvas.DrawText(corner + new Vector2(40f, 48f), plan.Name, size: 62f, HudColors.White);
        canvas.DrawText(
            new Vector2(canvas.Width - 60f, 950f),
            "ENTER ODER X: ÜBERSPRINGEN",
            size: 26f,
            HudColors.Gray,
            alignment: 1f);
    }

    /// <returns>What a kind of race is called.</returns>
    public static string GetName(StreetRaceKind kind) => kind switch
    {
        StreetRaceKind.Sprint => "SPRINT",
        StreetRaceKind.Circuit => "RUNDKURS",
        StreetRaceKind.Checkpoint => "KONTROLLPUNKT",
        StreetRaceKind.Drift => "DRIFT",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };

    private static void DrawOffer(HudCanvas canvas, StreetRaceEvent offered, Career? career, Span<char> buffer)
    {
        var plan = offered.Plan;
        var color = MapMarkers.GetColor(plan);
        var corner = new Vector2((canvas.Width - OfferWidth) / 2f, 306f);
        var showsUnlock = career != null && !career.HasWon(plan);
        var height = career == null ? 176f : showsUnlock ? 246f : 212f;
        canvas.DrawPanel(corner, new Vector2(OfferWidth, height), color);
        MapMarkers.DrawSign(canvas, corner + new Vector2(58f, 40f), MapMarkers.GetLetter(plan.Kind), color);
        canvas.DrawText(corner + new Vector2(84f, 24f), GetName(plan.Kind), size: 30f, color, glow: 0.6f);
        canvas.DrawText(corner + new Vector2(44f, 58f), plan.Name, size: 46f, HudColors.White);

        var line = new HudLine(buffer).Add(offered.Course.Length / 1000f, decimals: 1).Add(" KM");

        if (plan.Kind == StreetRaceKind.Circuit)
        {
            line = line.Add("   ").Add(plan.Laps).Add(" RUNDEN");
        }
        else if (plan.Kind == StreetRaceKind.Drift)
        {
            line = line.Add("   ZIEL ").Add(plan.TargetScore).Add(" PUNKTE");
        }

        canvas.DrawText(corner + new Vector2(36f, 108f), line.Text, size: 26f, HudColors.Gray);
        DrawLevels(canvas, corner + new Vector2(OfferWidth - 40f, 121f), plan.Opponents);
        var bottom = corner + new Vector2(OfferWidth / 2f, 140f);

        if (career != null)
        {
            DrawReward(canvas, corner + new Vector2(30f, 140f), plan, career, buffer);
            bottom.Y += 36f;
        }

        if (showsUnlock)
        {
            canvas.DrawText(
                corner + new Vector2(30f, 175f),
                plan.Unlocks is { } part
                    ? new HudLine(buffer).Add("SCHALTET FREI: ").Add(TuningNames.Get(part))
                        .Add(" STUFE ").Add(career!.GetUnlockedStage(part) + 1).Text
                    : "ÖFFNET DAS DUELL IM CANYON",
                size: 26f,
                HudColors.Cyan);
            bottom.Y += 34f;
        }

        canvas.DrawText(
            bottom,
            "ENTER ODER X: STARTEN",
            size: 28f,
            HudColors.White,
            alignment: 0.5f);
    }

    /// <summary>Draws the prize and what a victory means for the zone.</summary>
    private static void DrawReward(
        HudCanvas canvas, Vector2 left, StreetRacePlan plan, Career career, Span<char> buffer)
    {
        canvas.DrawText(
            left, new HudLine(buffer).AddMoney(career.GetPrize(plan)).Text, size: 28f, HudColors.Amber, glow: 0.4f);

        var right = left + new Vector2(OfferWidth - 90f, 2f);

        if (plan.Zone is not { } zone)
        {
            canvas.DrawText(right, "GEGEN MARA", size: 24f, HudColors.Magenta, alignment: 1f);
            return;
        }

        var text = new HudLine(buffer).Add(ZoneNames.Get(zone));
        var missing = career.GetMissingRaceCount(zone);
        text = career.Owns(zone) ? text.Add(" GEHÖRT DIR")
            : career.HasWon(plan) ? text.Add(": SCHON GEWONNEN")
            : missing == 1 ? text.Add(": LETZTES RENNEN")
            : text.Add(": NOCH ").Add(missing).Add(" RENNEN");
        canvas.DrawText(
            right,
            text.Text,
            size: 24f,
            career.Owns(zone) ? HudColors.Green : HudColors.Gray,
            alignment: 1f);
    }

    /// <summary>Draws a column of bars for each opponent, one bar for each level.</summary>
    private static void DrawLevels(HudCanvas canvas, Vector2 right, ReadOnlySpan<int> levels)
    {
        const float barWidth = 9f;
        const float carWidth = StreetRaceSettings.MaxLevel * (barWidth + 3f) + 14f;

        for (var car = 0; car < levels.Length; car++)
        {
            var left = right.X - (levels.Length - car) * carWidth;

            for (var i = 0; i < StreetRaceSettings.MaxLevel; i++)
            {
                var height = 8f + 7f * i;
                canvas.FillRectangle(
                    new Vector2(left + i * (barWidth + 3f), right.Y + 11f - height),
                    new Vector2(barWidth, height),
                    i < levels[car] ? HudColors.Red : HudColors.WithOpacity(HudColors.Gray, 0.45f));
            }
        }
    }

    private void DrawRace(
        HudCanvas canvas, StreetRacePlan plan, StreetRace race, in Pose player, Span<char> buffer)
    {
        var isFirst = race.PlayerRank == 1;
        var isUrgent = plan.TimeLimit > 0f && race.TimeLeft < HurryTime;
        var color = !isFirst || isUrgent ? HudColors.Red
            : plan.IsAlone ? MapMarkers.GetColor(plan.Kind) : HudColors.Green;
        var left = new Vector2(Margin, Margin);
        canvas.DrawPanel(left, new Vector2(PanelWidth, PanelHeight), color);

        if (plan.IsAlone)
        {
            canvas.DrawText(
                left + new Vector2(34f, 8f),
                new HudLine(buffer).Add(race.TimeLeft, decimals: 1).Text,
                size: 62f,
                color,
                glow: 0.7f);
        }
        else
        {
            canvas.DrawText(
                left + new Vector2(34f, -2f),
                new HudLine(buffer).Add(race.PlayerRank).Text,
                size: 84f,
                color,
                glow: 0.7f);
            canvas.DrawText(
                left + new Vector2(94f, 34f),
                new HudLine(buffer).Add("/ ").Add(race.RacerCount).Text,
                size: 34f,
                HudColors.Gray);
        }

        var gateCount = race.Course.Gates.Length - race.PlayerGate;
        var progress = new HudLine(buffer);
        progress = plan.Kind == StreetRaceKind.Circuit
            ? progress.Add("RUNDE ").Add(race.PlayerLap).Add("/").Add(plan.Laps)
            : gateCount == 1 ? progress.Add("ZIEL") : progress.Add(gateCount).Add(" TORE");
        canvas.DrawText(
            left + new Vector2(PanelWidth - 4f, 14f), progress.Text, size: 22f, HudColors.White, alignment: 1f);

        var gate = race.Course.Gates[race.PlayerGate].Pose.Position;
        canvas.DrawArrow(left + new Vector2(34f, 96f), size: 12f, player, gate, HudColors.Orange);
        canvas.DrawText(
            left + new Vector2(58f, 81f),
            new HudLine(buffer).Add((gate - player.Position).Length()).Add(" M").Text,
            size: 26f,
            HudColors.White);

        if (race.Drift is { } drift)
        {
            DrawDrift(canvas, plan, drift, buffer);
        }
    }

    private void DrawDrift(HudCanvas canvas, StreetRacePlan plan, DriftScore drift, Span<char> buffer)
    {
        const float width = 420f;
        var isEnough = drift.Total >= plan.TargetScore;
        var color = isEnough ? HudColors.Green : MapMarkers.GetColor(plan.Kind);
        var corner = new Vector2((canvas.Width - width) / 2f, Margin);
        canvas.DrawPanel(corner, new Vector2(width, 92f), color);
        canvas.DrawText(
            corner + new Vector2(width / 2f, 6f),
            new HudLine(buffer).Add(drift.Total).Add(" / ").Add(plan.TargetScore).Text,
            size: 48f,
            color,
            alignment: 0.5f,
            glow: 0.6f);

        // The current series would add this.
        var bar = new Vector2(width - 90f, 9f);
        var barCorner = corner + new Vector2(40f, 66f);
        canvas.DrawBar(
            barCorner, bar, (drift.Total + drift.Series) / plan.TargetScore, HudColors.WithOpacity(color, 0.4f));
        canvas.DrawBar(barCorner, bar, drift.Total / plan.TargetScore, color);

        if (drift.HasSeries)
        {
            // The hundreds are enough, otherwise the text would snap into place in every frame.
            var points = MathF.Floor(drift.Series / 100f) * 100f;
            series.Show(
                new HudLine(buffer).Add("+").Add(points).Add("  X").Add(drift.Multiplier).Text, HudColors.Amber);
        }
    }

    private void DrawResult(StreetRacePlan plan, StreetRace race, Span<char> buffer)
    {
        signal.Show(
            race.HasWon ? "GEWONNEN" : "VERLOREN", race.HasWon ? HudColors.Green : HudColors.Red);

        if (race.IsOutOfTime)
        {
            reason.Show("ZEIT ABGELAUFEN", HudColors.Red);
        }
        else if (race.Drift is { } drift)
        {
            reason.Show(
                new HudLine(buffer).Add(drift.Total).Add(" VON ").Add(plan.TargetScore).Add(" PUNKTEN").Text,
                HudColors.White);
        }
    }
}
