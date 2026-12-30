using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Roads;

namespace RacingGame.Hud;

/// <summary>
/// Draws streets, routes and places into a circle of the picture. Does not allocate once it is created.
/// </summary>
/// <param name="image">The streets.</param>
/// <param name="map">Knows the streets of a route.</param>
internal sealed class MapPainter(MapImage image, RoadMap map)
{
    private const uint EdgeColor = 0xFF1C1410;
    private const float MainStreetWidth = 14f;

    // How much wider than the street its edges are on the canvas. Those of a bridge cut the street below it.
    private const float EdgeWidth = 3f;
    private const float BridgeEdgeWidth = 8f;

    private const float TunnelOpacity = 0.45f;

    // A route needs fewer points than the street has cross-sections.
    private const int RouteStep = 8;

    private HudCanvas canvas = null!;
    private Vector2 center;
    private Vector2 focus;
    private Vector2 right;
    private float scale;
    private float radius;
    private float lineWidth;
    private uint lineColor;

    /// <summary>Must be called in every frame before anything is drawn.</summary>
    /// <param name="target">Where to draw.</param>
    /// <param name="newCenter">The middle of the map on the canvas.</param>
    /// <param name="newRadius">Nothing is drawn further away from the middle.</param>
    /// <param name="newFocus">The place in the middle of the map.</param>
    /// <param name="unitsPerMeter">The scale.</param>
    /// <param name="up">The direction in the world that points upwards.</param>
    public void Begin(
        HudCanvas target, Vector2 newCenter, float newRadius, WorldPosition newFocus, float unitsPerMeter, Vector3 up)
    {
        canvas = target;
        center = newCenter;
        radius = newRadius;
        focus = image.GetPoint(newFocus);
        scale = unitsPerMeter;

        var direction = new Vector2(up.X, up.Z);
        direction = direction.LengthSquared() > 0.0001f ? Vector2.Normalize(direction) : -Vector2.UnitY;
        right = new Vector2(-direction.Y, direction.X);
    }

    /// <summary>Fills all blocks with the color of their owner. Not limited to the circle.</summary>
    /// <param name="career">Knows the owners, or null if nothing belongs to the player.</param>
    /// <param name="opacity">From 0 to 1.</param>
    public void DrawZones(Career? career, float opacity)
    {
        foreach (var zone in image.Zones)
        {
            var color = HudColors.WithOpacity(MapMarkers.GetOwnerColor(career, zone.Style), opacity);

            foreach (var block in zone.Blocks)
            {
                foreach (var point in block)
                {
                    canvas.AddToPath(center + GetOffset(point));
                }

                canvas.FillPath(color);
            }
        }
    }

    /// <summary>Lets the streets of the quarter shine in the color of its owner.</summary>
    public void DrawOwner(uint color)
    {
        DrawLines(RoadStructure.Tunnel, minWidth: 0f, extraWidth: 26f, color, color);
        DrawLines(RoadStructure.None, minWidth: 0f, extraWidth: 26f, color, color);
        DrawLines(RoadStructure.Bridge, minWidth: 0f, extraWidth: 26f, color, color);
    }

    /// <summary>
    /// Draws tunnels first and bridges last. The edges of a level come first, so that streets run into each other
    /// without lines between them.
    /// </summary>
    /// <param name="minWidth">The smallest width on the canvas.</param>
    /// <param name="color">The color of streets.</param>
    /// <param name="mainColor">The color of wide streets.</param>
    public void DrawStreets(float minWidth, uint color, uint mainColor)
    {
        DrawLines(
            RoadStructure.Tunnel,
            minWidth,
            extraWidth: 0f,
            HudColors.WithOpacity(color, TunnelOpacity),
            HudColors.WithOpacity(mainColor, TunnelOpacity));
        DrawLines(RoadStructure.None, minWidth, EdgeWidth, EdgeColor, EdgeColor);
        DrawLines(RoadStructure.None, minWidth, extraWidth: 0f, color, mainColor);
        DrawLines(RoadStructure.Bridge, minWidth, BridgeEdgeWidth, EdgeColor, EdgeColor);
        DrawLines(RoadStructure.Bridge, minWidth, extraWidth: 0f, color, mainColor);
    }

    public void DrawRoute(MapRoute route, float width, uint color)
    {
        (lineWidth, lineColor) = (width, color);

        foreach (var leg in route.Legs)
        {
            var way = map.Ways[leg.Way];
            var from = GetOffset(way.GetSample(leg.First).Center);

            for (var i = leg.First; i < leg.Last;)
            {
                i = Math.Min(i + RouteStep, leg.Last);
                var to = GetOffset(way.GetSample(i).Center);
                AddSegment(from, to);
                from = to;
            }

        }

        canvas.StrokePath(lineWidth, lineColor);
    }

    /// <summary>Finds a place on the canvas.</summary>
    /// <param name="position">The place in the world.</param>
    /// <param name="margin">How far it has to be away from the edge of the map.</param>
    /// <param name="staysAtEdge">Whether places outside of the map are moved to its edge.</param>
    /// <param name="point">Receives the point on the canvas.</param>
    /// <returns>False if the place is not visible.</returns>
    public bool TryGetPoint(WorldPosition position, float margin, bool staysAtEdge, out Vector2 point)
    {
        var offset = GetOffset(position);
        var distance = offset.Length();
        var limit = radius - margin;

        if (distance > limit && staysAtEdge)
        {
            offset *= limit / distance;
        }

        point = center + offset;

        return distance <= limit || staysAtEdge;
    }

    /// <returns>A direction in the world as it is seen on the canvas.</returns>
    public Vector2 GetDirection(Vector3 direction)
    {
        var turned = Turn(new Vector2(direction.X, direction.Z));
        return turned.LengthSquared() > 0.0001f ? Vector2.Normalize(turned) : -Vector2.UnitY;
    }

    private void DrawLines(RoadStructure structure, float minWidth, float extraWidth, uint color, uint mainColor)
    {
        var visibleDistance = radius / scale;

        foreach (var line in image.Lines)
        {
            if (line.Structure != structure ||
                Vector2.Distance(line.Center, focus) > line.Radius + visibleDistance)
            {
                continue;
            }

            lineWidth = MathF.Max(line.Width * scale, minWidth) + extraWidth;
            lineColor = line.Width >= MainStreetWidth ? mainColor : color;
            var from = GetOffset(line.Points[0]);

            for (var i = 1; i < line.Points.Length; i++)
            {
                var to = GetOffset(line.Points[i]);
                AddSegment(from, to);
                from = to;
            }

            canvas.StrokePath(lineWidth, lineColor);
        }
    }

    /// <summary>Adds the part of a line that is inside of the circle.</summary>
    private void AddSegment(Vector2 from, Vector2 to)
    {
        var line = to - from;
        var a = line.LengthSquared();
        var b = Vector2.Dot(from, line);
        var discriminant = b * b - a * (from.LengthSquared() - radius * radius);

        if (a <= 0f || discriminant <= 0f)
        {
            return;
        }

        var root = MathF.Sqrt(discriminant);
        var enter = MathF.Max((-b - root) / a, 0f);
        var leave = MathF.Min((-b + root) / a, 1f);

        if (enter >= leave)
        {
            return;
        }

        if (!canvas.HasPath)
        {
            canvas.AddToPath(center + from + line * enter);
        }

        canvas.AddToPath(center + from + line * leave);

        if (leave < 1f)
        {
            // The line leaves the map and may come back at another place.
            canvas.StrokePath(lineWidth, lineColor);
        }
    }

    private Vector2 GetOffset(WorldPosition position) => GetOffset(image.GetPoint(position));

    /// <returns>A place relative to the center of the map on the canvas.</returns>
    private Vector2 GetOffset(Vector2 point) => Turn(point - focus) * scale;

    private Vector2 Turn(Vector2 offset) =>
        new(Vector2.Dot(offset, right), Vector2.Dot(offset, new Vector2(-right.Y, right.X)));
}
