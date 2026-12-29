using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;

namespace RacingGame.Hud;

/// <summary>
/// The big map of the quarter with zones, names of streets and the target of the player. North is always at the top.
/// Does not allocate.
/// </summary>
/// <param name="image">The streets.</param>
/// <param name="painter">Draws them.</param>
internal sealed class MapScreen(MapImage image, MapPainter painter)
{
    private static readonly StreetRaceKind[] RaceKinds = Enum.GetValues<StreetRaceKind>();

    /// <summary>The scale after opening in units per meter.</summary>
    public const float StartScale = 0.6f;

    private const float MinScale = 0.16f;
    private const float MaxScale = 2.5f;

    // How much of the picture the map moves in a second, and how strongly it zooms.
    private const float MoveSpeed = 900f;
    private const float ZoomSpeed = 1.6f;
    private const float ZoomPerWheelStep = 0.28f;
    private const float ZoomRate = 14f;

    // From this scale on, names of streets are more useful than names of zones.
    private const float StreetNameScale = 0.75f;

    private const float NameSize = 21f;
    private const int MaxNames = 96;

    // The same name appears again only after this distance in units.
    private const float NameDistance = 520f;

    private const uint Night = 0xF61A100A;

    // Dark enough for white names on the streets.
    private const uint StreetColor = 0xFF5C4C40;
    private const uint MainStreetColor = 0xFF8A7464;
    private const uint LandmarkColor = 0xFF8FD8FF;

    private readonly ShownName[] shownNames = new ShownName[MaxNames];
    private Vector2 focus;
    private Vector2 cursor;
    private float scale = StartScale;
    private float wantedScale = StartScale;
    private float width = HudCanvas.Height;

    /// <summary>Shows the surroundings of a place.</summary>
    public void Open(WorldPosition place)
    {
        focus = image.GetPoint(place);
        cursor = Vector2.Zero;
        scale = StartScale;
        wantedScale = StartScale;
    }

    /// <param name="input">What the player does.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    public void Update(in MapInput input, Vector2 windowSize, float deltaTime)
    {
        var unit = windowSize.Y / HudCanvas.Height;
        width = windowSize.X / unit;
        cursor = input.Pointer is { } pointer ? pointer / unit - GetCenter() : Vector2.Zero;

        var zoom = input.Zoom * ZoomSpeed * deltaTime + input.Wheel * ZoomPerWheelStep;
        wantedScale = Math.Clamp(wantedScale * MathF.Exp(zoom), MinScale, MaxScale);
        var newScale = scale + (wantedScale - scale) * (1f - MathF.Exp(-ZoomRate * deltaTime));

        // The place under the cursor stays there.
        focus += cursor * (1f / scale - 1f / newScale);
        scale = newScale;

        var move = new Vector2(input.Move.X, -input.Move.Y) * (MoveSpeed * deltaTime) - input.Drag / unit;
        focus = Vector2.Clamp(focus + move / scale, image.Min, image.Max);
    }

    /// <returns>The place in the world under the cursor.</returns>
    public WorldPosition GetCursorPlace() => image.GetPosition(focus + cursor / scale);

    /// <param name="canvas">Where to draw.</param>
    /// <param name="scene">What to show.</param>
    public void Draw(HudCanvas canvas, GameScene scene)
    {
        var center = GetCenter();
        var ownerColor = MapMarkers.GetOwnerColor(scene.Night?.Career);
        canvas.FillRectangle(Vector2.Zero, new Vector2(width, HudCanvas.Height), Night);
        painter.Begin(canvas, center, center.Length(), image.GetPosition(focus), scale, -Vector3.UnitZ);
        painter.DrawZones(scene.Night?.Career, opacity: 0.09f);
        painter.DrawStreets(minWidth: 3f, StreetColor, MainStreetColor);

        if (scene.Guide is { } guide)
        {
            var routeColor = MapMarkers.GetRouteColor(guide);
            painter.DrawRoute(guide.Route, width: 14f, HudColors.WithOpacity(routeColor, 0.3f));
            painter.DrawRoute(guide.Route, width: 6f, routeColor);
        }

        DrawNames(canvas, center, scene.Night?.Career);
        MapMarkers.DrawPlaces(canvas, painter, scene);
        MapMarkers.DrawCars(canvas, painter, scene);
        DrawPlayer(canvas, scene);
        DrawCursor(canvas, center + cursor);
        DrawFrame(canvas, scene, ownerColor);
    }

    private Vector2 GetCenter() => new Vector2(width, HudCanvas.Height) / 2f;

    private void DrawNames(HudCanvas canvas, Vector2 center, Career? career)
    {
        var count = 0;

        if (scale < StreetNameScale)
        {
            foreach (var zone in image.Zones)
            {
                var point = center + (zone.Center - focus) * scale;
                var size = scale < StartScale / 2f ? 26f : 40f;
                var half = new Vector2(canvas.GetTextWidth(zone.Name, size), size) / 2f;
                TryPlaceName(zone.Name, point, half, ref count);
                var color = career != null && career.Owns(zone.Style) ? MapMarkers.HideoutColor : HudColors.White;
                canvas.DrawText(
                    point - new Vector2(0f, size / 2f), zone.Name, size, color, alignment: 0.5f, glow: 0.8f);
            }
        }

        // A diamond with the name below it. The diamond stays where there is no room for the name.
        foreach (var landmark in image.Landmarks)
        {
            const float size = 9f;
            var point = center + (landmark.Position - focus) * scale;
            var textCenter = point + new Vector2(0f, size + 6f + NameSize / 2f);
            var half = new Vector2(canvas.GetTextWidth(landmark.Name, NameSize), NameSize) / 2f;
            DrawDiamond(canvas, point, size + 3f, Night);
            DrawDiamond(canvas, point, size, LandmarkColor);

            if (TryPlaceName(landmark.Name, textCenter, half, ref count))
            {
                var top = textCenter - new Vector2(0f, NameSize / 2f);
                canvas.DrawText(top, landmark.Name, NameSize, LandmarkColor, alignment: 0.5f);
            }
        }

        foreach (var label in image.Labels)
        {
            var point = center + (label.Position - focus) * scale;
            var textWidth = canvas.GetTextWidth(label.Text, NameSize);
            var direction = Vector2.Abs(label.Direction);
            var half = new Vector2(
                direction.X * textWidth + direction.Y * NameSize, direction.Y * textWidth + direction.X * NameSize) / 2f;

            // A name may be a little longer than its street, but it must not cover others.
            if (textWidth < label.Length * scale * 1.2f && IsVisible(point) && TryPlaceName(label.Text, point, half, ref count))
            {
                canvas.DrawTurnedText(point, label.Direction, label.Text, NameSize, HudColors.White);
            }
        }
    }

    private static void DrawDiamond(HudCanvas canvas, Vector2 center, float size, uint color)
    {
        var (across, down) = (new Vector2(size, 0f), new Vector2(0f, size));
        canvas.FillTriangle(center - across, center - down, center + across, color);
        canvas.FillTriangle(center + across, center + down, center - across, color);
    }

    private bool IsVisible(Vector2 point) =>
        point is { X: > 0f, Y: > 0f and < HudCanvas.Height } && point.X < width;

    private bool TryPlaceName(string text, Vector2 center, Vector2 half, ref int count)
    {
        var name = new ShownName(text, center, half);

        foreach (var other in shownNames.AsSpan(0, count))
        {
            var isRepeated = text == other.Text && Vector2.Distance(center, other.Center) < NameDistance;

            if (isRepeated || name.Overlaps(other))
            {
                return false;
            }
        }

        if (count == MaxNames)
        {
            return false;
        }

        shownNames[count++] = name;
        return true;
    }

    private void DrawPlayer(HudCanvas canvas, GameScene scene)
    {
        var pose = scene.Player.Body.Pose;

        if (painter.TryGetPoint(pose.Position, margin: 0f, staysAtEdge: false, out var point))
        {
            var pulse = canvas.Time % 1.4f / 1.4f;
            var color = HudColors.WithOpacity(HudColors.White, 0.7f * (1f - pulse));
            canvas.DrawArc(point, 14f + pulse * 26f, 0f, MathF.Tau, thickness: 3f, color);
            var direction = painter.GetDirection(Vector3.Transform(-Vector3.UnitZ, pose.Orientation));
            MapMarkers.DrawCar(canvas, point, size: 16f, direction, HudColors.White);
        }
    }

    private static void DrawCursor(HudCanvas canvas, Vector2 point)
    {
        const float gap = 9f;
        const float length = 13f;

        for (var i = 0; i < 4; i++)
        {
            var direction = HudCanvas.GetDirection(i * MathF.PI / 2f);
            canvas.DrawLine(point + direction * gap, point + direction * (gap + length), 5f, 0xC0000000);
            canvas.DrawLine(point + direction * gap, point + direction * (gap + length), 2.5f, HudColors.White);
        }
    }

    private void DrawFrame(HudCanvas canvas, GameScene scene, uint ownerColor)
    {
        canvas.DrawPanel(new Vector2(44f, 36f), new Vector2(380f, 104f), ownerColor);
        canvas.DrawText(new Vector2(78f, 38f), "SÜD-VIERTEL", size: 52f, HudColors.White);
        var owned = scene.Night?.Career.OwnedZoneCount ?? 0;
        Span<char> buffer = stackalloc char[48];
        canvas.DrawText(
            new Vector2(72f, 98f),
            owned == image.Zones.Length ? "DEIN REVIER"
                : owned == 0 ? "MARAS REVIER"
                : new HudLine(buffer).Add("DEINE ZONEN: ").Add(owned).Add(" VON ").Add(image.Zones.Length).Text,
            size: 28f,
            owned > 0 ? MapMarkers.HideoutColor : ownerColor,
            glow: 0.6f);

        DrawLegend(canvas);

        const string help =
            "STICK / WASD  BEWEGEN     TRIGGER / Q E / RAD  ZOOM     A / ENTER / KLICK  ZIEL     " +
            "X  ZIEL LÖSCHEN     B / M  ZURÜCK";
        var helpWidth = canvas.GetTextWidth(help, size: 22f) + 48f;
        var position = new Vector2((width - helpWidth) / 2f, HudCanvas.Height - 62f);
        canvas.DrawPanel(position, new Vector2(helpWidth, 36f), HudColors.Cyan);
        canvas.DrawText(position + new Vector2(24f, 6f), help, size: 22f, HudColors.Gray);
    }

    private void DrawLegend(HudCanvas canvas)
    {
        const float lineHeight = 38f;
        var position = new Vector2(width - 292f, 36f);
        canvas.DrawPanel(position, new Vector2(248f, lineHeight * 9f + 16f), HudColors.Cyan);
        var point = position + new Vector2(50f, 27f);

        DrawEntry("U", MapMarkers.HideoutColor, "UNTERSCHLUPF");

        foreach (var kind in RaceKinds)
        {
            DrawEntry(MapMarkers.GetLetter(kind), MapMarkers.GetColor(kind), StreetRaceDisplay.GetName(kind));
        }

        DrawEntry("M", MapMarkers.MaraColor, "MARA");
        MapMarkers.DrawCar(canvas, point, size: 11f, -Vector2.UnitY, HudColors.White);
        DrawLine("DU");
        MapMarkers.DrawCar(canvas, point, size: 11f, -Vector2.UnitY, MapMarkers.PoliceColor);
        DrawLine("POLIZEI");
        MapMarkers.DrawTarget(canvas, point);
        DrawLine("DEIN ZIEL");

        void DrawEntry(string letter, uint color, string text)
        {
            MapMarkers.DrawSign(canvas, point, letter, color);
            DrawLine(text);
        }

        void DrawLine(string text)
        {
            canvas.DrawText(point + new Vector2(26f, -13f), text, size: 25f, HudColors.White);
            point += new Vector2(-lineHeight * 0.2f, lineHeight);
        }
    }

    private readonly record struct ShownName(string Text, Vector2 Center, Vector2 Half)
    {
        public bool Overlaps(in ShownName other)
        {
            var gap = Vector2.Abs(Center - other.Center) - Half - other.Half;
            return gap is { X: < 0f, Y: < 0f };
        }
    }
}
