using System.Numerics;
using ImGuiNET;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Tuning;

namespace RacingGame.Hud;

/// <summary>
/// The surface that all displays draw on, with their font and their common shapes. The picture is always 1080 units
/// high, so everything covers the same part of it in every window. Does not allocate once it is created.
/// </summary>
internal sealed class HudCanvas
{
    public const float Height = 1080f;

    /// <summary>Shapes lean as much as the italic font, relative to their height.</summary>
    public const float Lean = 0.2f;

    private const string FontFile = "fonts/ChakraPetch-BoldItalic.ttf";

    private const uint GlassTop = 0xD81C120C;
    private const uint GlassBottom = 0x9038241A;
    private const uint Shadow = 0xB0000000;

    // Soft light around text consists of copies in a circle.
    private const int GlowCopies = 8;
    private const float GlowOpacity = 0.09f;

    // ImGui creates more than 100,000 points for some very short arcs if it chooses the number itself.
    private const float SegmentAngle = MathF.PI / 64f;

    private const int MetalParts = 32;
    private const float MetalLightAngle = -2.2f;
    private const uint DarkMetal = 0xFF38302C;
    private const uint BrightMetal = 0xFFF4ECE4;

    // The sizes of the font in units. Others are scaled from the next larger one.
    private static readonly float[] FontSizes = [22f, 34f, 56f, 110f];

    private readonly ImFontPtr[] fonts;
    private ImDrawListPtr drawList;
    private float unit = 1f;

    /// <param name="atlas">Receives the font.</param>
    /// <param name="maxHeight">The height in pixels up to which text is sharp.</param>
    public HudCanvas(ImFontAtlasPtr atlas, float maxHeight)
    {
        var path = DataFolder.GetPath(FontFile);

        if (!File.Exists(path))
        {
            // ImGui would end the process.
            throw new FileNotFoundException("The font of the displays is missing.", path);
        }

        fonts = [.. FontSizes.Select(size => atlas.AddFontFromFileTTF(path, MathF.Round(size * maxHeight / Height)))];
    }

    /// <summary>The width of the picture in units.</summary>
    public float Width { get; private set; }

    /// <summary>The time since the last frame in seconds.</summary>
    public float DeltaTime { get; private set; }

    /// <summary>The time in seconds for things that blink.</summary>
    public float Time { get; private set; }

    /// <summary>Must be called in every frame before anything is drawn.</summary>
    /// <param name="windowSize">The size of the window in pixels.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    public void Begin(Vector2 windowSize, float deltaTime)
    {
        drawList = ImGui.GetBackgroundDrawList();
        unit = windowSize.Y / Height;
        Width = windowSize.X / unit;
        DeltaTime = deltaTime;

        // Starts again after an hour, before blinking gets uneven.
        Time = (Time + deltaTime) % 3600f;
    }

    /// <returns>The width of a text in units.</returns>
    public float GetTextWidth(ReadOnlySpan<char> text, float size)
    {
        var font = GetFont(size);
        ImGui.PushFont(font);
        var width = ImGui.CalcTextSize(text).X;
        ImGui.PopFont();

        return width / font.FontSize * size;
    }

    /// <param name="position">The upper edge, at the left, the middle or the right depending on the alignment.</param>
    /// <param name="text">The text.</param>
    /// <param name="size">The height of a line.</param>
    /// <param name="color">The color.</param>
    /// <param name="alignment">0 for left, 0.5 for centered, 1 for right.</param>
    /// <param name="glow">How strongly the text shines, 1 for a neon sign.</param>
    public void DrawText(
        Vector2 position, ReadOnlySpan<char> text, float size, uint color, float alignment = 0f, float glow = 0f)
    {
        var font = GetFont(size);
        var pixels = (position - new Vector2(GetTextWidth(text, size) * alignment, 0f)) * unit;
        pixels = new Vector2(MathF.Round(pixels.X), MathF.Round(pixels.Y));
        var opacity = (color >> 24) / 255f;
        var pixelSize = size * unit;

        drawList.PushTextureID(font.ContainerAtlas.TexID);

        if (glow > 0f)
        {
            for (var i = 0; i < GlowCopies; i++)
            {
                var (sin, cos) = MathF.SinCos(i * MathF.Tau / GlowCopies);
                drawList.AddText(
                    font,
                    pixelSize,
                    pixels + new Vector2(cos, sin) * (size * 0.07f * unit),
                    HudColors.WithOpacity(color, GlowOpacity * glow),
                    text);
            }
        }

        drawList.AddText(
            font, pixelSize, pixels + new Vector2(size * 0.05f * unit), HudColors.WithOpacity(Shadow, opacity), text);
        drawList.AddText(font, pixelSize, pixels, color, text);
        drawList.PopTextureID();
    }

    /// <summary>Draws a text along a line.</summary>
    /// <param name="center">The middle of the text.</param>
    /// <param name="direction">The direction in which it is written, with the length 1.</param>
    /// <param name="text">The text.</param>
    /// <param name="size">The height of a line.</param>
    /// <param name="color">The color.</param>
    public void DrawTurnedText(Vector2 center, Vector2 direction, ReadOnlySpan<char> text, float size, uint color)
    {
        // ImGui leaves out letters outside of the picture, so the text is written in its middle and moved afterwards.
        var middle = new Vector2(Width, Height) / 2f;
        var first = drawList.VtxBuffer.Size;
        DrawText(middle - new Vector2(0f, size / 2f), text, size, color, alignment: 0.5f);
        var vertices = drawList.VtxBuffer;

        for (var i = first; i < vertices.Size; i++)
        {
            var vertex = vertices[i];
            var offset = vertex.pos - middle * unit;
            vertex.pos = center * unit + offset.X * direction + offset.Y * new Vector2(-direction.Y, direction.X);
        }
    }

    /// <summary>Draws a leaning plate of dark glass with a bright edge at its left.</summary>
    /// <param name="min">The upper left corner without the leaning.</param>
    /// <param name="size">Its size.</param>
    /// <param name="accent">The color of the edge.</param>
    /// <param name="opacity">1 for the usual glass.</param>
    public void DrawPanel(Vector2 min, Vector2 size, uint accent, float opacity = 1f)
    {
        var top = HudColors.WithOpacity(GlassTop, opacity);
        var bottom = HudColors.WithOpacity(GlassBottom, opacity);
        DrawLeaning(min, size, top, bottom);

        const float edgeWidth = 5f;
        accent = HudColors.WithOpacity(accent, opacity);
        DrawLeaning(min - new Vector2(edgeWidth + 3f, 0f), size with { X = edgeWidth }, accent, accent);

        // A thin reflection at the upper edge.
        var lean = new Vector2(size.Y * Lean, 0f);
        drawList.AddLine(
            (min + lean) * unit,
            (min + lean + new Vector2(size.X, 0f)) * unit,
            HudColors.WithOpacity(0x50FFFFFF, opacity),
            MathF.Max(unit, 1f));
    }

    /// <summary>Draws a leaning bar that fills from the left.</summary>
    /// <param name="min">The upper left corner.</param>
    /// <param name="size">Its size.</param>
    /// <param name="share">How much is filled, from 0 to 1.</param>
    /// <param name="color">The color of the filled part.</param>
    /// <param name="opacity">1 if it is fully visible.</param>
    public void DrawBar(Vector2 min, Vector2 size, float share, uint color, float opacity = 1f)
    {
        var background = HudColors.WithOpacity(Shadow, opacity);
        DrawLeaning(min, size, background, background);

        if (share > 0f)
        {
            color = HudColors.WithOpacity(color, opacity);
            var bright = HudColors.Mix(color, color | 0x00FFFFFF, 0.45f);
            DrawLeaning(min, size with { X = size.X * MathF.Min(share, 1f) }, bright, color);
        }
    }

    /// <summary>Draws an arrow that points to a place in the world.</summary>
    /// <param name="center">Its middle.</param>
    /// <param name="size">Half of its length.</param>
    /// <param name="player">The place and the direction of the player. Upwards means straight ahead.</param>
    /// <param name="target">The place to point at.</param>
    /// <param name="color">The color.</param>
    public void DrawArrow(Vector2 center, float size, in Pose player, WorldPosition target, uint color)
    {
        var local = Vector3.Transform(target - player.Position, Quaternion.Conjugate(player.Orientation));
        var direction = new Vector2(local.X, local.Z);
        direction = direction.LengthSquared() > 0.01f ? Vector2.Normalize(direction) : -Vector2.UnitY;
        var side = new Vector2(-direction.Y, direction.X) * (size * 0.8f);
        var tip = center + direction * size;
        var notch = center - direction * (size * 0.45f);
        var back = center - direction * size;

        FillTriangle(tip, notch, back + side, color);
        FillTriangle(tip, back - side, notch, HudColors.Mix(color, 0xFF000000, 0.3f));
    }

    public void FillRectangle(Vector2 min, Vector2 size, uint color) =>
        drawList.AddRectFilled(min * unit, (min + size) * unit, color);

    public void FillCircle(Vector2 center, float radius, uint color) =>
        drawList.AddCircleFilled(center * unit, radius * unit, color);

    public void FillTriangle(Vector2 a, Vector2 b, Vector2 c, uint color) =>
        drawList.AddTriangleFilled(a * unit, b * unit, c * unit, color);

    public void DrawLine(Vector2 from, Vector2 to, float thickness, uint color) =>
        drawList.AddLine(from * unit, to * unit, color, thickness * unit);

    /// <summary>Whether a line was begun and not drawn yet.</summary>
    public bool HasPath { get; private set; }

    /// <summary>Continues a line with many points, which <see cref="StrokePath"/> draws.</summary>
    public void AddToPath(Vector2 point)
    {
        drawList.PathLineTo(point * unit);
        HasPath = true;
    }

    /// <summary>Draws the line and forgets it.</summary>
    public void StrokePath(float thickness, uint color)
    {
        drawList.PathStroke(color, ImDrawFlags.None, thickness * unit);
        HasPath = false;
    }

    /// <summary>Fills the area inside of the line, which must run clockwise, and forgets it.</summary>
    public void FillPath(uint color)
    {
        drawList.PathFillConcave(color);
        HasPath = false;
    }

    /// <summary>Draws the rim of a round instrument, which reflects light from two directions.</summary>
    public void DrawMetalRing(Vector2 center, float radius, float thickness)
    {
        for (var i = 0; i < MetalParts; i++)
        {
            var from = i * MathF.Tau / MetalParts;
            var to = (i + 1) * MathF.Tau / MetalParts;
            FillRing(center, radius - thickness, radius, from, to, GetMetal(from), GetMetal(to));
        }

        DrawArc(center, radius - thickness, 0f, MathF.Tau, thickness: 1.2f, 0xFF000000);
        DrawArc(center, radius, 0f, MathF.Tau, thickness: 1.2f, DarkMetal);
    }

    /// <param name="center">The center of the circle.</param>
    /// <param name="radius">The radius of the middle of the line.</param>
    /// <param name="from">The angle where it starts, 0 points to the right and angles grow clockwise.</param>
    /// <param name="to">The angle where it ends.</param>
    /// <param name="thickness">The width of the line.</param>
    /// <param name="color">The color.</param>
    public void DrawArc(Vector2 center, float radius, float from, float to, float thickness, uint color)
    {
        if (to <= from)
        {
            return;
        }

        var segments = (int)MathF.Ceiling((to - from) / SegmentAngle);
        drawList.PathArcTo(center * unit, radius * unit, from, to, segments);
        drawList.PathStroke(color, ImDrawFlags.None, thickness * unit);
    }

    /// <summary>Fills a part of a ring whose color changes from one end to the other.</summary>
    /// <param name="center">The center of the circle.</param>
    /// <param name="inner">The inner radius.</param>
    /// <param name="outer">The outer radius.</param>
    /// <param name="from">The angle where it starts, 0 points to the right and angles grow clockwise.</param>
    /// <param name="to">The angle where it ends.</param>
    /// <param name="start">The color at the start.</param>
    /// <param name="end">The color at the end.</param>
    public void FillRing(
        Vector2 center, float inner, float outer, float from, float to, uint start, uint end)
    {
        if (to <= from)
        {
            return;
        }

        var segments = (int)MathF.Ceiling((to - from) / SegmentAngle);
        var direction = GetDirection(from);
        var color = start;

        for (var i = 1; i <= segments; i++)
        {
            var share = (float)i / segments;
            var nextDirection = GetDirection(from + (to - from) * share);
            var nextColor = HudColors.Mix(start, end, share);
            FillQuad(
                center + direction * inner,
                center + direction * outer,
                center + nextDirection * outer,
                center + nextDirection * inner,
                color,
                color,
                nextColor,
                nextColor);
            direction = nextDirection;
            color = nextColor;
        }
    }

    /// <param name="angle">0 points to the right and angles grow clockwise.</param>
    /// <returns>The direction on the picture.</returns>
    public static Vector2 GetDirection(float angle)
    {
        var (sin, cos) = MathF.SinCos(angle);
        return new Vector2(cos, sin);
    }

    private static uint GetMetal(float angle)
    {
        var light = MathF.Pow(MathF.Abs(MathF.Cos(angle - MetalLightAngle)), 5f);
        return HudColors.Mix(DarkMetal, BrightMetal, light);
    }

    /// <summary>Fills a shape between two horizontal edges, the upper one of which is moved to the right.</summary>
    private void DrawLeaning(Vector2 min, Vector2 size, uint top, uint bottom)
    {
        var lean = new Vector2(size.Y * Lean, 0f);
        var width = new Vector2(size.X, 0f);
        var lowerLeft = min + new Vector2(0f, size.Y);
        FillQuad(min + lean, min + lean + width, lowerLeft + width, lowerLeft, top, top, bottom, bottom);

        // The quad has hard edges. Thin lines in its color smooth the leaning ones.
        var color = HudColors.Mix(top, bottom, 0.5f);
        var thickness = MathF.Max(unit * 0.8f, 1f);
        drawList.AddLine((min + lean) * unit, lowerLeft * unit, color, thickness);
        drawList.AddLine((min + lean + width) * unit, (lowerLeft + width) * unit, color, thickness);
    }

    private void FillQuad(
        Vector2 a, Vector2 b, Vector2 c, Vector2 d, uint colorA, uint colorB, uint colorC, uint colorD)
    {
        var white = ImGui.GetFontTexUvWhitePixel();
        drawList.PrimReserve(idx_count: 6, vtx_count: 6);
        drawList.PrimVtx(a * unit, white, colorA);
        drawList.PrimVtx(b * unit, white, colorB);
        drawList.PrimVtx(c * unit, white, colorC);
        drawList.PrimVtx(a * unit, white, colorA);
        drawList.PrimVtx(c * unit, white, colorC);
        drawList.PrimVtx(d * unit, white, colorD);
    }

    private ImFontPtr GetFont(float size)
    {
        for (var i = 0; i < FontSizes.Length; i++)
        {
            if (size <= FontSizes[i])
            {
                return fonts[i];
            }
        }

        return fonts[^1];
    }
}
