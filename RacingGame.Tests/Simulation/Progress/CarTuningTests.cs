using NUnit.Framework;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Progress;

public sealed class CarTuningTests
{
    private static readonly StreetRacePlan[] Races = [.. TestData.StreetRacePlans.Where(race => !race.IsBossRace)];

    [Test]
    public void AStageNeedsAVictoryAndMoney()
    {
        var race = Races.First(race => race.Unlocks == TuningPart.Turbo);
        var career = new Career(TestData.ProgressSettings, Races, money: 0);
        var tuning = Create(career);
        Assert.That(tuning.GetOffer(TuningPart.Turbo), Is.EqualTo(TuningOffer.Locked));
        Assert.That(career.FindUnlockingRace(TuningPart.Turbo), Is.SameAs(race));

        career.WinRace(race);
        Assert.That(career.UnlockedPart, Is.EqualTo(TuningPart.Turbo));
        Assert.That(tuning.GetOffer(TuningPart.Turbo), Is.EqualTo(TuningOffer.TooExpensive), "The prize is not safe.");
        Assert.That(tuning.TryBuy(TuningPart.Turbo), Is.False);

        career.Save();
        var (money, changes) = (career.Money.Saved, career.ChangeCount);
        var price = tuning.GetPrice(TuningPart.Turbo);
        career = new Career(TestData.ProgressSettings, Races, money: price, wonRaces: career.WonRaces);
        tuning = Create(career);
        var promised = tuning.GetNextPerformance(TuningPart.Turbo);
        Assert.That(tuning.TryBuy(TuningPart.Turbo));

        Assert.That(money, Is.Positive);
        Assert.That(changes, Is.EqualTo(2));
        Assert.That(career.Money.Saved, Is.Zero);
        Assert.That(career.ChangeCount, Is.EqualTo(1), "The purchase has to be saved.");
        Assert.That(tuning.GetStage(TuningPart.Turbo), Is.EqualTo(1));
        Assert.That(tuning.Performance, Is.EqualTo(promised));
        Assert.That(tuning.Performance.PassingTime, Is.LessThan(CarPerformance.Of(TestData.CarSettings).PassingTime));
        Assert.That(tuning.GetOffer(TuningPart.Turbo), Is.EqualTo(TuningOffer.Locked));
    }

    [Test]
    public void WinningARaceAgainUnlocksNothing()
    {
        var career = new Career(TestData.ProgressSettings, Races);
        career.WinRace(Races[0]);
        var stage = career.GetUnlockedStage(Races[0].Unlocks!.Value);
        career.WinRace(Races[0]);

        Assert.That(career.GetUnlockedStage(Races[0].Unlocks!.Value), Is.EqualTo(stage));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void EveryOrderOfVictoriesLeadsToTheBestCar(int seed)
    {
        var career = new Career(TestData.ProgressSettings, Races, money: 1_000_000);
        var tuning = Create(career);
        var order = Races.ToArray();
        new Random(seed).Shuffle(order);
        BuyEverything(tuning);
        Assert.That(tuning.GetMounted().Values.Sum(), Is.Positive, "Some parts can be bought from the beginning.");

        foreach (var race in order)
        {
            var before = tuning.GetMounted().Values.Sum();
            career.WinRace(race);
            Assert.That(tuning.GetOffer(race.Unlocks!.Value), Is.EqualTo(TuningOffer.Available), race.Name);
            BuyEverything(tuning);
            Assert.That(tuning.GetMounted().Values.Sum(), Is.EqualTo(before + 1));
        }

        foreach (var part in TuningCatalog.Parts)
        {
            Assert.That(tuning.GetOffer(part), Is.EqualTo(TuningOffer.Complete));
            Assert.That(career.FindUnlockingRace(part), Is.Null);
            Assert.That(tuning.GetPrice(part), Is.Zero);
        }
    }

    [Test]
    public void ThePartsSurviveARestart()
    {
        var career = new Career(TestData.ProgressSettings, Races, money: 100_000);
        var tuning = Create(career);
        BuyEverything(tuning);
        var restored = new CarTuning(
            TestData.TuningCatalog, career, TestData.CarSettings, mounted: tuning.GetMounted());

        Assert.That(restored.Car, Is.EqualTo(tuning.Car));
        Assert.That(restored.Car, Is.Not.EqualTo(TestData.CarSettings));
    }

    /// <summary>The prizes of all races must not pay for everything, but the way there must not be endless.</summary>
    [Test]
    public void ThePartsCostMoreThanTheFirstVictoriesBring()
    {
        var price = TuningCatalog.Parts.ToArray().Sum(
            part => Enumerable.Range(1, TuningCatalog.StageCount).Sum(
                stage => TestData.TuningCatalog.Get(part, stage).Price));
        var prizes = Races.Sum(race => race.Prize);
        TestContext.Out.WriteLine($"Parts {price} $, first victories {prizes} $");

        Assert.That(price, Is.InRange(1.5f * prizes, 3f * prizes));
    }

    private static CarTuning Create(Career career) => new(TestData.TuningCatalog, career, TestData.CarSettings);

    private static void BuyEverything(CarTuning tuning)
    {
        foreach (var part in TuningCatalog.Parts)
        {
            while (tuning.TryBuy(part))
            {
            }
        }
    }
}
