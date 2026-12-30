namespace RacingGame.Simulation.Progress;

/// <summary>
/// The look of the player's car. Everything can be looked at before it is paid. What was bought once stays theirs.
/// </summary>
public sealed class CarStyling
{
    private readonly StyleCatalog catalog;
    private readonly Career career;
    private readonly Dictionary<StylePart, HashSet<int>> owned = [];

    /// <param name="catalog">What everything costs.</param>
    /// <param name="career">Pays for it.</param>
    /// <param name="mounted">The look from earlier nights.</param>
    /// <param name="ownedParts">The parts that were bought before, or null for none.</param>
    public CarStyling(
        StyleCatalog catalog,
        Career career,
        in CarStyle mounted,
        IReadOnlyDictionary<StylePart, int[]>? ownedParts = null)
    {
        this.catalog = catalog;
        this.career = career;
        Mounted = mounted;

        foreach (var part in Enum.GetValues<StylePart>())
        {
            // A part that does not exist any more becomes the one from the factory.
            var isKnown = mounted.Get(part) >= 0 && mounted.Get(part) < catalog.GetVariantCount(part);
            Mounted = isKnown ? Mounted : Mounted.With(part, 0);
            owned[part] = [0, Mounted.Get(part), .. ownedParts?.GetValueOrDefault(part) ?? []];
        }

        Shown = Mounted;
    }

    /// <summary>What the player has paid for.</summary>
    public CarStyle Mounted { get; private set; }

    /// <summary>What is visible now.</summary>
    public CarStyle Shown { get; private set; }

    /// <summary>Whether the visible paint is not paid yet.</summary>
    public bool HasNewPaint => Mounted.WithPaintOf(Shown) != Mounted;

    public int PaintPrice => catalog.Paint;

    /// <summary>Changes only what is visible.</summary>
    public void ShowPaint(in CarStyle paint) => Shown = Shown.WithPaintOf(paint);

    /// <summary>Shows the next or the previous variant of a part.</summary>
    /// <param name="part">The part.</param>
    /// <param name="step">1 or -1.</param>
    public void ShowNext(StylePart part, int step)
    {
        var count = catalog.GetVariantCount(part);
        Shown = Shown.With(part, (Shown.Get(part) + step + count) % count);
    }

    /// <summary>Shows what is mounted again.</summary>
    public void Reset() => Shown = Mounted;

    /// <returns>The price of the visible variant, 0 if the player owns it.</returns>
    public int GetPrice(StylePart part) =>
        owned[part].Contains(Shown.Get(part)) ? 0 : catalog.Parts[part][Shown.Get(part)];

    /// <returns>Whether the visible variant is mounted.</returns>
    public bool IsMounted(StylePart part) => Mounted.Get(part) == Shown.Get(part);

    /// <summary>Mounts the visible variant and pays for it if necessary. May allocate memory.</summary>
    /// <returns>False if there is not enough money or nothing to do.</returns>
    public bool TryMount(StylePart part)
    {
        if (IsMounted(part) || !career.TryPay(GetPrice(part)))
        {
            return false;
        }

        owned[part].Add(Shown.Get(part));
        Mounted = Mounted.With(part, Shown.Get(part));

        return true;
    }

    /// <returns>False if there is not enough money or nothing to do.</returns>
    public bool TryPaint()
    {
        if (!HasNewPaint || !career.TryPay(PaintPrice))
        {
            return false;
        }

        Mounted = Mounted.WithPaintOf(Shown);

        return true;
    }

    /// <summary>Allocates memory.</summary>
    /// <returns>All variants that the player owns.</returns>
    public Dictionary<StylePart, int[]> GetOwned() =>
        owned.ToDictionary(pair => pair.Key, pair => pair.Value.Order().ToArray());
}
