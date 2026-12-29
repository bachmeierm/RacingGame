namespace RacingGame.Hud;

/// <summary>Joins words and numbers without allocations.</summary>
/// <remarks>String interpolation into a span allocates until the runtime has optimized it.</remarks>
/// <param name="buffer">Receives the text.</param>
internal ref struct HudLine(Span<char> buffer)
{
    private readonly Span<char> buffer = buffer;
    private int length;

    public readonly ReadOnlySpan<char> Text => buffer[..length];

    public HudLine Add(ReadOnlySpan<char> text)
    {
        text.CopyTo(buffer[length..]);
        length += text.Length;

        return this;
    }

    /// <param name="number">Is rounded to a whole number.</param>
    public HudLine Add(float number)
    {
        ((int)MathF.Round(number)).TryFormat(buffer[length..], out var digits);
        length += digits;

        return this;
    }
}
