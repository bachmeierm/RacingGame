using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Police;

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

    // Where the police suspects the player during a search, in meters.
    private const float SearchRadius = 70f;

    private const uint Face = 0xE8160E0A;
    private const uint StreetColor = 0xFFB4A698;
    private const uint MainStreetColor = 0xFFE4D8CC;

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

        painter.DrawOwner(HudColors.WithOpacity(MapMarkers.GetOwnerColor(scene.Night?.Respect), 0.07f));
        painter.DrawStreets(minWidth: 3.5f, StreetColor, MainStreetColor);

        if (scene.Guide is { } guide)
        {
            var routeColor = MapMarkers.GetRouteColor(guide);
            painter.DrawRoute(guide.Route, width: 11f, HudColors.WithOpacity(routeColor, 0.3f));
            painter.DrawRoute(guide.Route, width: 5f, routeColor);
        }

        MapMarkers.DrawPlaces(canvas, painter, scene);
        MapMarkers.DrawCars(canvas, painter, scene);

        if (painter.TryGetPoint(pose.Position, margin: 0f, staysAtEdge: true, out var player))
        {
            MapMarkers.DrawCar(canvas, player, size: 13f, -Vector2.UnitY, HudColors.White);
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

    private void DrawNorth(HudCanvas canvas, Vector2 center)
    {
        var point = center + painter.GetDirection(-Vector3.UnitZ) * (Radius - 3f);
        canvas.FillCircle(point, 12f, 0xFF201812);
        canvas.DrawText(point - new Vector2(1f, 11f), "N", size: 20f, HudColors.Cyan, alignment: 0.5f);
    }
}
