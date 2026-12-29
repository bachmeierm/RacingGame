using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Hud;

/// <summary>
/// Shows the streets around the player at the lower left as a round instrument that turns with the car. Does not
/// allocate.
/// </summary>
/// <param name="painter">Draws the streets.</param>
internal sealed class Minimap(MapPainter painter)
{
    /// <summary>How much of the lower edge of the picture belongs to the name of the street, in units.</summary>
    public const float StreetNameHeight = 52f;

    private const float Radius = 142f;
    private const float Margin = 36f;
    private const float RimThickness = 5f;

    // The player sees more of what is ahead than of what is behind.
    private const float PlayerOffset = 38f;

    // The distance from the player to the edge in meters, which grows with the speed in m/s.
    private const float MinRange = 170f;
    private const float RangePerSpeed = 3.2f;
    private const float MaxRange = 400f;
    private const float ZoomRate = 1.5f;

    // How often the lights of the hunters change between red and blue in a second.
    private const float FlashRate = 3f;

    // Where the police suspects the player during a search, in meters.
    private const float SearchRadius = 70f;

    private const uint Face = 0xE8160E0A;

    private float range = MinRange;

    /// <param name="canvas">Where to draw.</param>
    /// <param name="scene">What to show.</param>
    public void Draw(HudCanvas canvas, GameScene scene)
    {
        var pose = scene.Player.Body.Pose;
        var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
        var speed = scene.Player.Body.LinearVelocity.Length();
        var wantedRange = Math.Clamp(MinRange + speed * RangePerSpeed, MinRange, MaxRange);
        range += (wantedRange - range) * (1f - MathF.Exp(-ZoomRate * canvas.DeltaTime));

        var center = new Vector2(Margin + Radius, HudCanvas.Height - Margin - StreetNameHeight - Radius);
        var scale = (Radius - RimThickness) / range;
        var level = Vector3.Normalize(forward with { Y = 0f } + new Vector3(0f, 0f, -0.0001f));
        var focus = pose.Position + level * (PlayerOffset / scale);

        canvas.FillCircle(center, Radius, Face);
        painter.Begin(canvas, center, Radius - RimThickness, focus, scale, forward);

        if (scene.Police is { Pursuit: { State: PursuitState.Search } pursuit })
        {
            DrawSearch(canvas, pursuit.LastKnownPosition, SearchRadius * scale);
        }

        painter.DrawStreets(minWidth: 3.5f);
        painter.DrawRoute(scene.Guide!.Route, width: 11f, HudColors.WithOpacity(HudColors.Amber, 0.3f));
        painter.DrawRoute(scene.Guide.Route, width: 5f, HudColors.Amber);
        DrawPlaces(canvas, scene);
        DrawCars(canvas, scene);

        if (painter.TryGetPoint(pose.Position, margin: 0f, staysAtEdge: true, out var player))
        {
            DrawCar(canvas, player, size: 13f, -Vector2.UnitY, HudColors.White);
        }

        canvas.DrawMetalRing(center, Radius, RimThickness);
        DrawNorth(canvas, center);
    }

    private void DrawSearch(HudCanvas canvas, WorldPosition place, float radius)
    {
        if (painter.TryGetPoint(place, radius, staysAtEdge: true, out var point))
        {
            var opacity = 0.25f + 0.1f * MathF.Sin(canvas.Time * 6f);
            canvas.FillCircle(point, radius, HudColors.WithOpacity(HudColors.Blue, opacity));
        }
    }

    private void DrawPlaces(HudCanvas canvas, GameScene scene)
    {
        if (scene.Sprint is { } sprint)
        {
            if (sprint.Current is { Phase: not SprintPhase.Finished } current)
            {
                DrawGates(canvas, sprint.Course.Gates[current.PlayerGate..]);
            }
            else
            {
                DrawPlace(canvas, sprint.Course.Gates[0].Pose.Position, "S", HudColors.Orange, staysAtEdge: false);
            }
        }

        if (scene.Night is { } night)
        {
            // Something to save makes the hideout the next goal.
            var isGoal = night.Respect.Tonight > 0;
            DrawPlace(canvas, night.Hideout.Pose.Position, "U", HudColors.Green, isGoal);

            if (scene.Boss is { } boss && scene.Race is not { Duel: not null })
            {
                var isNextGoal = !isGoal && boss.Respect is { IsMaraUnlocked: true, HasBeatenMara: false };
                DrawPlace(canvas, boss.Position, "M", HudColors.Magenta, isNextGoal);
            }
        }
    }

    private void DrawGates(HudCanvas canvas, ReadOnlySpan<SprintGate> gates)
    {
        for (var i = gates.Length - 1; i >= 0; i--)
        {
            // The next one is always visible.
            if (painter.TryGetPoint(gates[i].Pose.Position, margin: 10f, staysAtEdge: i == 0, out var point))
            {
                canvas.FillCircle(point, i == 0 ? 9f : 6f, 0xFF000000);
                canvas.FillCircle(point, i == 0 ? 7f : 4f, i == 0 ? HudColors.Orange : HudColors.Amber);
            }
        }
    }

    private void DrawPlace(HudCanvas canvas, WorldPosition position, string letter, uint color, bool staysAtEdge)
    {
        if (!painter.TryGetPoint(position, margin: 14f, staysAtEdge, out var point))
        {
            return;
        }

        canvas.FillCircle(point, 14f, 0xFF000000);
        canvas.FillCircle(point, 12f, color);
        canvas.DrawText(point - new Vector2(1f, 12f), letter, size: 22f, 0xFF100804, alignment: 0.5f);
    }

    private void DrawCars(HudCanvas canvas, GameScene scene)
    {
        var isRed = canvas.Time * FlashRate % 1f < 0.5f;

        foreach (var car in scene.PoliceCars)
        {
            if (car.Vehicle.IsActive && !car.IsWrecked)
            {
                var isAlarmed = car.IsHunting || car.IsBlocking;
                var color = isAlarmed && isRed ? HudColors.Red : HudColors.Blue;
                DrawVehicle(canvas, car.Vehicle, color, staysAtEdge: false);
            }
        }

        var isRacing = scene.Race is { Duel: not null } || scene.Sprint is { UsesOpponent: true };

        if (isRacing && scene.Opponent is { } opponent)
        {
            DrawVehicle(canvas, opponent, HudColors.Magenta, staysAtEdge: true);
        }
    }

    private void DrawVehicle(HudCanvas canvas, Vehicle vehicle, uint color, bool staysAtEdge)
    {
        var pose = vehicle.Body.Pose;

        if (painter.TryGetPoint(pose.Position, margin: 9f, staysAtEdge, out var point))
        {
            var direction = painter.GetDirection(Vector3.Transform(-Vector3.UnitZ, pose.Orientation));
            DrawCar(canvas, point, size: 10f, direction, color);
        }
    }

    /// <summary>An arrow head in the direction of the car with a dark edge.</summary>
    private static void DrawCar(HudCanvas canvas, Vector2 point, float size, Vector2 direction, uint color)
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

    private void DrawNorth(HudCanvas canvas, Vector2 center)
    {
        var point = center + painter.GetDirection(-Vector3.UnitZ) * (Radius - 3f);
        canvas.FillCircle(point, 12f, 0xFF201812);
        canvas.DrawText(point - new Vector2(1f, 11f), "N", size: 20f, HudColors.Cyan, alignment: 0.5f);
    }
}
