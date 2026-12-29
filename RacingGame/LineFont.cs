using System.Numerics;
using ImGuiNET;

namespace RacingGame;

/// <summary>
/// Draws digits and a few letters as slanted lines. They stay sharp at any size, unlike the built-in font of ImGui.
/// Does not allocate once it is created.
/// </summary>
internal sealed class LineFont
{
    // The grid on which the characters are defined, Y points down.
    private const int GridWidth = 2;
    private const int GridHeight = 4;

    // Relative to the height of a character.
    private const float Width = 0.5f;
    private const float Spacing = 0.24f;
    private const float Slant = 0.12f;

    // Lines as points of the grid, each as column and row.
    private readonly (char Character, Vector2[][] Lines)[] characters =
    [
        Create('0', "10 20 24 04 00 10"),
        Create('1', "10 14"),
        Create('2', "00 20 22 02 04 24"),
        Create('3', "00 20 24 04", "02 22"),
        Create('4', "00 02 22", "20 24"),
        Create('5', "20 00 02 22 24 04"),
        Create('6', "20 00 04 24 22 02"),
        Create('7', "00 20 24"),
        Create('8', "10 20 24 04 00 10", "02 22"),
        Create('9', "22 02 00 20 24 04"),
        Create('R', "04 00 20 22 02", "12 24"),
        Create('k', "00 04", "22 03 24"),
        Create('m', "04 02 22 24", "12 14"),
        Create('h', "00 04", "02 22 24"),
        Create('/', "04 20")
    ];

    /// <param name="drawList">Receives the lines.</param>
    /// <param name="text">Only characters that this font has.</param>
    /// <param name="center">The center of the text in pixels.</param>
    /// <param name="height">The height of the text in pixels.</param>
    /// <param name="thickness">The width of the lines in pixels.</param>
    /// <param name="color">The color as ImGui packs it.</param>
    public void Draw(
        ImDrawListPtr drawList,
        ReadOnlySpan<char> text,
        Vector2 center,
        float height,
        float thickness,
        uint color)
    {
        var advance = (Width + Spacing) * height;
        var textWidth = text.Length * advance - Spacing * height;
        var origin = center - new Vector2(textWidth, height) / 2f;

        foreach (var character in text)
        {
            foreach (var line in GetLines(character))
            {
                foreach (var point in line)
                {
                    drawList.PathLineTo(origin + point * height);
                }

                drawList.PathStroke(color, ImDrawFlags.None, thickness);
            }

            origin.X += advance;
        }
    }

    private Vector2[][] GetLines(char character)
    {
        foreach (var (candidate, lines) in characters)
        {
            if (candidate == character)
            {
                return lines;
            }
        }

        throw new ArgumentException($"The font has no character '{character}'.", nameof(character));
    }

    private static (char Character, Vector2[][] Lines) Create(char character, params string[] lines) =>
        (character, [.. lines.Select(line => line.Split(' ').Select(GetPoint).ToArray())]);

    /// <returns>The point relative to a character with the height 1.</returns>
    private static Vector2 GetPoint(string gridPoint)
    {
        var x = (gridPoint[0] - '0') / (float)GridWidth;
        var y = (gridPoint[1] - '0') / (float)GridHeight;

        return new Vector2(x * Width + (0.5f - y) * Slant, y);
    }
}
