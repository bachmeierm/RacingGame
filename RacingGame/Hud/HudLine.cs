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

    /// <param name="number">Is rounded.</param>
    /// <param name="decimals">The number of digits behind the comma.</param>
    public HudLine Add(float number, int decimals)
    {
        var scale = 1;

        for (var i = 0; i < decimals; i++)
        {
            scale *= 10;
        }

        var scaled = (int)MathF.Round(MathF.Abs(number) * scale);
        var line = Add(number < 0f ? "-" : "").Add(scaled / scale).Add(",");

        for (var digit = scale / 10; digit > 0; digit /= 10)
        {
            line = line.Add(scaled / digit % 10);
        }

        return line;
    }

    /// <param name="number">Is rounded to a whole number.</param>
    public HudLine Add(float number)
    {
        ((int)MathF.Round(number)).TryFormat(buffer[length..], out var digits);
        length += digits;

        return this;
    }
}
