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
        var line = Add(number < 0f ? "-" : "").Add(scaled / scale).Add(decimals > 0 ? "," : "");

        for (var digit = scale / 10; digit > 0; digit /= 10)
        {
            line = line.Add(scaled / digit % 10);
        }

        return line;
    }

    /// <param name="amount">Not negative.</param>
    public HudLine AddMoney(int amount)
    {
        var group = 1;

        while (amount / group >= 1000)
        {
            group *= 1000;
        }

        var line = Add(amount / group);

        for (group /= 1000; group > 0; group /= 1000)
        {
            var digits = amount / group % 1000;
            line = line.Add(".").Add(digits / 100).Add(digits / 10 % 10).Add(digits % 10);
        }

        return line.Add(" $");
    }

    /// <param name="number">Is rounded to a whole number.</param>
    public HudLine Add(float number)
    {
        ((int)MathF.Round(number)).TryFormat(buffer[length..], out var digits);
        length += digits;

        return this;
    }
}
