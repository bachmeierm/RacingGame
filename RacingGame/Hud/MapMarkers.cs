using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>Draws places and cars, the same way on all maps. Does not allocate.</summary>
internal static class MapMarkers
{
    public const uint HideoutColor = HudColors.Green;
    public const uint RaceColor = HudColors.Orange;
    public const uint MaraColor = HudColors.Magenta;
    public const uint TargetColor = HudColors.Cyan;
    public const uint PoliceColor = HudColors.Blue;

    // How often the lights of the hunters change between red and blue in a second.
    private const float FlashRate = 3f;

    /// <summary>Draws the hideout, the start or the gates of the race, Mara and the target of the player.</summary>
    public static void DrawPlaces(HudCanvas canvas, MapPainter painter, GameScene scene)
    {
        if (scene.Sprint is { } sprint)
        {
            if (sprint.Current is { Phase: not SprintPhase.Finished } current)
            {
                DrawGates(canvas, painter, sprint.Course.Gates[current.PlayerGate..]);
            }
            else
            {
                DrawPlace(canvas, painter, sprint.Course.Gates[0].Pose.Position, "S", RaceColor, staysAtEdge: false);
            }
        }

        if (scene.Night is { } night)
        {
            // Something to save makes the hideout the next goal.
            var isGoal = night.Respect.Tonight > 0;
            DrawPlace(canvas, painter, night.Hideout.Pose.Position, "U", HideoutColor, isGoal);

            if (scene.Boss is { } boss && scene.Race is not { Duel: not null })
            {
                var isNextGoal = !isGoal && boss.Respect is { IsMaraUnlocked: true, HasBeatenMara: false };
                DrawPlace(canvas, painter, boss.Position, "M", MaraColor, isNextGoal);
            }
        }

        if (scene.Guide?.Target is { } target &&
            painter.TryGetPoint(target, margin: 12f, staysAtEdge: true, out var point))
        {
            DrawTarget(canvas, point);
        }
    }

    /// <summary>Draws the police and the opponent of a race.</summary>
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

        var isRacing = scene.Race is { Duel: not null } || scene.Sprint is { UsesOpponent: true };

        if (isRacing && scene.Opponent is { } opponent)
        {
            DrawVehicle(canvas, painter, opponent, MaraColor, staysAtEdge: true);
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
    public static uint GetOwnerColor(Respect? respect) => respect is { HasBeatenMara: true } ? HideoutColor : MaraColor;

    public static uint GetRouteColor(RouteGuide guide) => guide.IsInRace ? HudColors.Amber : TargetColor;

    private static void DrawGates(HudCanvas canvas, MapPainter painter, ReadOnlySpan<SprintGate> gates)
    {
        for (var i = gates.Length - 1; i >= 0; i--)
        {
            // The next one is always visible.
            if (painter.TryGetPoint(gates[i].Pose.Position, margin: 10f, staysAtEdge: i == 0, out var point))
            {
                canvas.FillCircle(point, i == 0 ? 9f : 6f, 0xFF000000);
                canvas.FillCircle(point, i == 0 ? 7f : 4f, i == 0 ? RaceColor : HudColors.Amber);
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
