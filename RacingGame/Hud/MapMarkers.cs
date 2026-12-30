using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>Draws places and cars, the same way on all maps. Does not allocate.</summary>
internal static class MapMarkers
{
    public const uint HideoutColor = HudColors.Green;
    public const uint GateColor = HudColors.Orange;
    public const uint MaraColor = HudColors.Magenta;
    public const uint TargetColor = HudColors.Cyan;
    public const uint OpponentColor = HudColors.Red;
    public const uint PoliceColor = HudColors.Blue;
    public const uint HidingPlaceColor = HudColors.LightBlue;
    public const uint BreakerColor = HudColors.Yellow;

    // How often the lights of the hunters change between red and blue in a second.
    private const float FlashRate = 3f;

    /// <returns>The letter on the sign of a race.</returns>
    public static string GetLetter(StreetRaceKind kind) => kind switch
    {
        StreetRaceKind.Sprint => "S",
        StreetRaceKind.Circuit => "R",
        StreetRaceKind.Checkpoint => "K",
        StreetRaceKind.Drift => "D",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };

    /// <returns>The color of a kind of race on maps and displays.</returns>
    public static uint GetColor(StreetRaceKind kind) => kind switch
    {
        StreetRaceKind.Sprint => HudColors.Orange,
        StreetRaceKind.Circuit => HudColors.LightBlue,
        StreetRaceKind.Checkpoint => HudColors.Yellow,
        StreetRaceKind.Drift => HudColors.Pink,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null)
    };

    /// <returns>The color of a race on displays.</returns>
    public static uint GetColor(StreetRacePlan plan) => plan.IsBossRace ? MaraColor : GetColor(plan.Kind);

    /// <summary>Draws the hideout, what helps against the police, the starts or gates of the races, Mara and the target of the player.</summary>
    public static void DrawPlaces(HudCanvas canvas, MapPainter painter, GameScene scene)
    {
        if (scene.StreetRaces is { } races)
        {
            if (races.Current is { Phase: not StreetRacePhase.Finished } race)
            {
                // The gates of the next laps are at the same places.
                var end = Math.Min(race.PlayerGate + race.Course.GatesPerLap, race.Course.Gates.Length);
                DrawGates(canvas, painter, race.Course.Gates[race.PlayerGate..end]);
            }
            else
            {
                foreach (var offered in races.Events)
                {
                    // Mara has her own sign.
                    if (offered.Plan.IsBossRace)
                    {
                        continue;
                    }

                    // Races that are still to win stand out.
                    var kind = offered.Plan.Kind;
                    var isWon = scene.Night?.Career.HasWon(offered.Plan) == true;
                    var color = isWon ? HudColors.Gray : GetColor(kind);
                    DrawPlace(canvas, painter, offered.Start, GetLetter(kind), color, staysAtEdge: false);
                }
            }
        }

        if (scene.Police is { } police)
        {
            DrawEscapes(canvas, painter, police);
        }

        if (scene.Night is { } night)
        {
            // Something to save makes the hideout the next goal.
            var isGoal = night.Career.Money.Tonight > 0;
            DrawPlace(canvas, painter, night.Hideout.Pose.Position, "U", HideoutColor, isGoal);

            if (scene.Boss is { IsWaiting: true } boss)
            {
                var isNextGoal = !isGoal && boss.Career is { IsMaraUnlocked: true, HasBeatenMara: false };
                DrawPlace(canvas, painter, boss.Position, "M", MaraColor, isNextGoal);
            }
        }

        if (scene.Guide?.Target is { } target &&
            painter.TryGetPoint(target, margin: 12f, staysAtEdge: true, out var point))
        {
            DrawTarget(canvas, point);
        }
    }

    /// <summary>Draws the police and the opponents of a race.</summary>
    public static void DrawCars(HudCanvas canvas, MapPainter painter, GameScene scene)
    {
        var isRed = canvas.Time * FlashRate % 1f < 0.5f;

        foreach (var car in scene.PoliceCars)
        {
            if (car.Vehicle.IsActive && !car.IsWrecked)
            {
                var isAlarmed = car.IsHunting || car.IsBlocking;
                var color = isAlarmed && isRed ? HudColors.Red : PoliceColor;
                DrawVehicle(canvas, painter, car.Vehicle, color, staysAtEdge: false);
            }
        }

        if (scene.Race is { Duel: not null } && scene.Opponent is { } mara)
        {
            DrawVehicle(canvas, painter, mara, MaraColor, staysAtEdge: true);
        }

        if (scene.StreetRaces is { Current: not null } races)
        {
            foreach (var opponent in races.Opponents)
            {
                if (opponent.IsActive)
                {
                    var color = races.CurrentEvent!.Plan.IsBossRace ? MaraColor : OpponentColor;
                    DrawVehicle(canvas, painter, opponent, color, staysAtEdge: true);
                }
            }
        }
    }

    /// <summary>A round sign with a letter.</summary>
    public static void DrawSign(HudCanvas canvas, Vector2 point, string letter, uint color)
    {
        canvas.FillCircle(point, 14f, 0xFF000000);
        canvas.FillCircle(point, 12f, color);
        canvas.DrawText(point - new Vector2(1f, 12f), letter, size: 22f, 0xFF100804, alignment: 0.5f);
    }

    /// <summary>A ring around a point.</summary>
    public static void DrawTarget(HudCanvas canvas, Vector2 point)
    {
        canvas.FillCircle(point, 12f, 0xFF000000);
        canvas.FillCircle(point, 10f, TargetColor);
        canvas.FillCircle(point, 6f, 0xFF000000);
        canvas.FillCircle(point, 3.5f, TargetColor);
    }

    /// <summary>An arrow head in the direction of the car with a dark edge.</summary>
    public static void DrawCar(HudCanvas canvas, Vector2 point, float size, Vector2 direction, uint color)
    {
        var side = new Vector2(-direction.Y, direction.X);
        DrawHead(size + 3f, 0xFF000000);
        DrawHead(size, color);

        void DrawHead(float length, uint fill)
        {
            var tip = point + direction * length;
            var notch = point - direction * (length * 0.45f);
            var back = point - direction * (length * 0.9f);
            canvas.FillTriangle(tip, back + side * (length * 0.75f), notch, fill);
            canvas.FillTriangle(tip, notch, back - side * (length * 0.75f), fill);
        }
    }

    /// <returns>The color of whoever owns the quarter.</returns>
    public static uint GetOwnerColor(Career? career) => career is { HasBeatenMara: true } ? HideoutColor : MaraColor;

    /// <returns>The color of whoever owns the zone.</returns>
    public static uint GetOwnerColor(Career? career, BlockStyle zone) =>
        career != null && career.Owns(zone) ? HideoutColor : MaraColor;

    public static uint GetRouteColor(RouteGuide guide) => guide.IsInRace ? HudColors.Amber : TargetColor;

    /// <summary>Draws what helps against the police.</summary>
    private static void DrawEscapes(HudCanvas canvas, MapPainter painter, PoliceForce police)
    {
        foreach (var place in police.HidingPlaces)
        {
            DrawPlace(canvas, painter, place.Pose.Position, "V", HidingPlaceColor, staysAtEdge: false);
        }

        for (var i = 0; i < police.Breakers?.Count; i++)
        {
            var color = police.Breakers.IsReady(i) ? BreakerColor : HudColors.Gray;
            DrawPlace(canvas, painter, police.Breakers.GetPosition(i), "!", color, staysAtEdge: false);
        }
    }

    private static void DrawGates(HudCanvas canvas, MapPainter painter, ReadOnlySpan<RaceGate> gates)
    {
        for (var i = gates.Length - 1; i >= 0; i--)
        {
            // The next one is always visible.
            if (painter.TryGetPoint(gates[i].Pose.Position, margin: 10f, staysAtEdge: i == 0, out var point))
            {
                canvas.FillCircle(point, i == 0 ? 9f : 6f, 0xFF000000);
                canvas.FillCircle(point, i == 0 ? 7f : 4f, i == 0 ? GateColor : HudColors.Amber);
            }
        }
    }

    private static void DrawPlace(
        HudCanvas canvas, MapPainter painter, WorldPosition position, string letter, uint color, bool staysAtEdge)
    {
        if (painter.TryGetPoint(position, margin: 14f, staysAtEdge, out var point))
        {
            DrawSign(canvas, point, letter, color);
        }
    }

    private static void DrawVehicle(
        HudCanvas canvas, MapPainter painter, Vehicle vehicle, uint color, bool staysAtEdge)
    {
        var pose = vehicle.Body.Pose;

        if (painter.TryGetPoint(pose.Position, margin: 9f, staysAtEdge, out var point))
        {
            var direction = painter.GetDirection(Vector3.Transform(-Vector3.UnitZ, pose.Orientation));
            DrawCar(canvas, point, size: 10f, direction, color);
        }
    }
}
