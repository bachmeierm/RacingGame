namespace RacingGame.Simulation.Progress;

/// <summary>What the looks cost, in $.</summary>
public sealed record StyleCatalog
{
    /// <summary>The price for a new paint in any color.</summary>
    public required int Paint { get; init; }

    /// <summary>The price of every variant of each part. The first one belongs to the car and is free.</summary>
    public required Dictionary<StylePart, int[]> Parts { get; init; }

    public int GetVariantCount(StylePart part) => Parts[part].Length;

    /// <exception cref="ArgumentException">Something is missing or makes no sense.</exception>
    public void Validate()
    {
        foreach (var part in Enum.GetValues<StylePart>())
        {
            if (!Parts.TryGetValue(part, out var prices) ||
                prices is not [0, ..] ||
                prices[1..].Any(price => price <= 0))
            {
                throw new ArgumentException($"{part} needs prices, of which only the first one is 0.");
            }
        }
    }
}
