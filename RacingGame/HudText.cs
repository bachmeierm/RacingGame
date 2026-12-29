using System.Numerics;
using ImGuiNET;

namespace RacingGame;

/// <summary>Text with a shadow on top of the picture, in one size. Does not allocate.</summary>
internal sealed class HudText
{
    private const uint Shadow = 0xC0000000;

    private readonly ImFontPtr font;

    /// <param name="size">In pixels of the built-in font, whose size must be a multiple of 13.</param>
    /// <param name="scale">Enlarges the text on displays with a high resolution.</param>
    /// <param name="addFont">Adds the built-in font in a size in pixels.</param>
    public HudText(float size, float scale, Func<float, ImFontPtr> addFont) =>
        font = addFont(MathF.Round(size * scale));

    /// <summary>The height of a line in pixels.</summary>
    public float Height => font.FontSize;

    /// <summary>Joins a number with the text around it.</summary>
    /// <param name="buffer">Receives the text.</param>
    /// <param name="before">What comes first.</param>
    /// <param name="number">A whole number.</param>
    /// <param name="after">What comes last.</param>
    /// <returns>The used part of the buffer.</returns>
    /// <remarks>String interpolation into a span allocates until the runtime has optimized it.</remarks>
    public static ReadOnlySpan<char> Write(Span<char> buffer, string before, int number, string after = "")
    {
        before.CopyTo(buffer);
        number.TryFormat(buffer[before.Length..], out var digits);
        var length = before.Length + digits;
        after.CopyTo(buffer[length..]);

        return buffer[..(length + after.Length)];
    }

    public float GetWidth(ReadOnlySpan<char> text)
    {
        ImGui.PushFont(font);
        var width = ImGui.CalcTextSize(text).X;
        ImGui.PopFont();

        return width;
    }

    /// <param name="top">The middle of the upper edge in pixels.</param>
    /// <param name="text">The text.</param>
    /// <param name="color">The color as ImGui packs it.</param>
    public void DrawCentered(Vector2 top, ReadOnlySpan<char> text, uint color) =>
        DrawLeft(top - new Vector2(GetWidth(text) / 2f, 0f), text, color);

    /// <param name="left">The upper left corner in pixels.</param>
    /// <param name="text">The text.</param>
    /// <param name="color">The color as ImGui packs it.</param>
    public void DrawLeft(Vector2 left, ReadOnlySpan<char> text, uint color)
    {
        var position = new Vector2(MathF.Round(left.X), MathF.Round(left.Y));
        var drawList = ImGui.GetBackgroundDrawList();
        drawList.PushTextureID(font.ContainerAtlas.TexID);
        drawList.AddText(font, font.FontSize, position + new Vector2(font.FontSize / 13f), Shadow, text);
        drawList.AddText(font, font.FontSize, position, color, text);
        drawList.PopTextureID();
    }

    /// <param name="right">The upper right corner in pixels.</param>
    /// <param name="text">The text.</param>
    /// <param name="color">The color as ImGui packs it.</param>
    public void DrawRight(Vector2 right, ReadOnlySpan<char> text, uint color) =>
        DrawLeft(right - new Vector2(GetWidth(text), 0f), text, color);
}
