using System.Numerics;

namespace RacingGame.Hud;

/// <summary>
/// A short text in the middle of the picture that snaps into place when it changes and fades when nobody shows it
/// anymore. Does not allocate once it is created.
/// </summary>
/// <param name="y">The upper edge in units of the canvas.</param>
/// <param name="size">The height of the text.</param>
internal sealed class HudMessage(float y, float size)
{
    private const int Capacity = 64;

    // How fast the text shrinks to its size, and how much larger it starts.
    private const float SnapRate = 16f;
    private const float SnapScale = 0.45f;

    // In seconds.
    private const float FadeInTime = 0.06f;
    private const float FadeOutTime = 0.22f;

    private readonly char[] text = new char[Capacity];
    private int length;
    private uint color;
    private float age;
    private float opacity;
    private bool isShown;

    /// <summary>Must be called in every frame in which the text is visible.</summary>
    public void Show(ReadOnlySpan<char> newText, uint newColor)
    {
        if ((!isShown && opacity <= 0f) || !newText.SequenceEqual(text.AsSpan(0, length)))
        {
            newText.CopyTo(text);
            length = newText.Length;
            age = 0f;
        }

        color = newColor;
        isShown = true;
    }

    /// <summary>Must be called in every frame after all calls of <see cref="Show"/>.</summary>
    public void Draw(HudCanvas canvas)
    {
        var change = isShown ? canvas.DeltaTime / FadeInTime : -canvas.DeltaTime / FadeOutTime;
        opacity = Math.Clamp(opacity + change, 0f, 1f);
        isShown = false;

        if (opacity <= 0f)
        {
            return;
        }

        var snap = MathF.Exp(-age * SnapRate);
        var currentSize = size * (1f + SnapScale * snap);
        var line = text.AsSpan(0, length);
        var width = canvas.GetTextWidth(line, currentSize);
        var center = canvas.Width / 2f;
        var middle = y + size / 2f;

        var panel = new Vector2(width + size * 1.2f, size * 1.25f);
        var corner = new Vector2(center - size * 0.1f, middle) - panel / 2f;
        canvas.DrawPanel(corner, panel, color, opacity);
        canvas.DrawText(
            new Vector2(center, middle - currentSize / 2f),
            line,
            currentSize,
            HudColors.WithOpacity(color, opacity),
            alignment: 0.5f,
            glow: 0.6f + 2f * snap);
        age += canvas.DeltaTime;
    }
}
