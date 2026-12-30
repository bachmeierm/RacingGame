using NUnit.Framework;
using RacingGame.Simulation.Progress;

namespace RacingGame.Tests.Simulation.Progress;

public sealed class CarStylingTests
{
    private static readonly StyleCatalog Catalog = new()
    {
        Paint = 300,
        Parts = new Dictionary<StylePart, int[]>
        {
            [StylePart.Rims] = [0, 600],
            [StylePart.Spoiler] = [0, 500, 900],
            [StylePart.Hood] = [0, 700],
            [StylePart.Underglow] = [0, 600]
        }
    };

    private Career career = null!;

    [SetUp]
    public void SetUp() => career = new Career(TestData.ProgressSettings, TestData.StreetRacePlans, money: 1500);

    [Test]
    public void APartIsPaidOnlyOnce()
    {
        var styling = new CarStyling(Catalog, career, CarStyle.Stock);
        styling.ShowNext(StylePart.Spoiler, 1);
        Assert.That(styling.Mounted, Is.EqualTo(CarStyle.Stock));
        Assert.That(styling.TryMount(StylePart.Spoiler));
        Assert.That(styling.TryMount(StylePart.Spoiler), Is.False);
        Assert.That(career.Money.Saved, Is.EqualTo(1000));

        // Taking it off and putting it back on is free, but has to be stored.
        var changeCount = career.ChangeCount;
        styling.ShowNext(StylePart.Spoiler, -1);
        Assert.That(styling.TryMount(StylePart.Spoiler));
        styling.ShowNext(StylePart.Spoiler, 1);
        Assert.That(styling.GetPrice(StylePart.Spoiler), Is.Zero);
        Assert.That(styling.TryMount(StylePart.Spoiler));
        Assert.That(career.Money.Saved, Is.EqualTo(1000));
        Assert.That(career.ChangeCount, Is.EqualTo(changeCount + 2));
    }

    [Test]
    public void WithoutMoneyOnlyThePreviewChanges()
    {
        var styling = new CarStyling(Catalog, new Career(TestData.ProgressSettings, []), CarStyle.Stock);
        styling.ShowNext(StylePart.Hood, 1);
        styling.ShowPaint(CarStyle.Stock with { Hue = 0f });

        Assert.That(styling.TryMount(StylePart.Hood), Is.False);
        Assert.That(styling.TryPaint(), Is.False);
        Assert.That(styling.Shown.Hood, Is.EqualTo(1));
        Assert.That(styling.Mounted, Is.EqualTo(CarStyle.Stock));

        styling.Reset();
        Assert.That(styling.Shown, Is.EqualTo(CarStyle.Stock));
    }

    [Test]
    public void PaintAndPartsArePaidSeparately()
    {
        var styling = new CarStyling(Catalog, career, CarStyle.Stock);
        styling.ShowNext(StylePart.Rims, 1);
        styling.ShowPaint(CarStyle.Stock with { IsMatte = true });
        Assert.That(styling.TryPaint());

        Assert.That(career.Money.Saved, Is.EqualTo(1200));
        Assert.That(styling.Mounted, Is.EqualTo(CarStyle.Stock with { IsMatte = true }));
        Assert.That(styling.Shown.Rims, Is.EqualTo(1));
    }

    [Test]
    public void TheOwnedPartsComeBack()
    {
        var before = new CarStyling(Catalog, career, CarStyle.Stock);
        before.ShowNext(StylePart.Spoiler, 1);
        before.TryMount(StylePart.Spoiler);
        before.ShowNext(StylePart.Spoiler, 1);
        before.TryMount(StylePart.Spoiler);

        var after = new CarStyling(Catalog, career, before.Mounted, before.GetOwned());
        Assert.That(after.Mounted, Is.EqualTo(before.Mounted));
        after.ShowNext(StylePart.Spoiler, -1);
        Assert.That(after.GetPrice(StylePart.Spoiler), Is.Zero);
    }

    [Test]
    public void AnUnknownPartBecomesTheOneFromTheFactory()
    {
        var styling = new CarStyling(Catalog, career, CarStyle.Stock with { Rims = 9, Spoiler = 2 });

        Assert.That(styling.Mounted, Is.EqualTo(CarStyle.Stock with { Spoiler = 2 }));
    }
}
