using NUnit.Framework;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Progress;

public sealed class CareerTests
{
    private static readonly ProgressSettings Settings = TestData.ProgressSettings with
    {
        EscapePerHeatLevel = 100,
        Takedown = 50,
        TakedownStyle = 25,
        NearMiss = 5,
        Race = 300,
        MoneyPerRespect = 2f,
        MaxRespectBonus = 1f,
        FullBonusRespect = 1000,
        RepeatedPrizeShare = 0.5f,
        MaraUnlockZones = 2
    };

    private static readonly StreetRacePlan[] Races =
    [
        CreateRace("A", BlockStyle.Harbor), CreateRace("B", BlockStyle.Harbor), CreateRace("C", BlockStyle.Neon)
    ];

    [Test]
    public void BiggerRisksBringMore()
    {
        var career = new Career(Settings, Races);
        career.AddNearMiss();
        career.AddTakedown(TakedownKind.Simple);
        career.AddEscape(heatLevel: 3);

        Assert.That(career.Respect.Tonight, Is.EqualTo(355));
        Assert.That(career.Respect.LastGain, Is.EqualTo(355));
        Assert.That(career.Money.Tonight, Is.EqualTo(710));
        Assert.That(career.Money.Saved, Is.Zero);
    }

    [Test]
    public void OnlyTheLootOfTheNightGetsLost()
    {
        var career = new Career(Settings, Races, respect: 200, money: 1000);
        career.WinRace(Races[0]);
        career.LoseTonight();

        Assert.That(career.Respect.Tonight, Is.Zero);
        Assert.That(career.Respect.Saved, Is.EqualTo(200));
        Assert.That(career.Money.Tonight, Is.Zero);
        Assert.That(career.Money.Saved, Is.EqualTo(1000));
        Assert.That(career.Money.HasNewGain, Is.False);
        Assert.That(career.HasWon(Races[0]), "The victory stays.");
    }

    [Test]
    public void TheHideoutMakesTheLootSafe()
    {
        var career = new Career(Settings, Races, respect: 200, money: 1000);
        career.Save();
        Assert.That(career.HasJustSaved, Is.False, "There was nothing to save.");
        Assert.That(career.ChangeCount, Is.Zero);

        career.AddTakedown(TakedownKind.Simple);
        career.Save();
        career.LoseTonight();

        Assert.That(career.Respect.Saved, Is.EqualTo(250));
        Assert.That(career.Money.Saved, Is.EqualTo(1100));
        Assert.That(career.HasJustSaved);
        Assert.That(career.ChangeCount, Is.EqualTo(1));
    }

    [Test]
    public void RespectRaisesPrizesAndRepetitionsLowerThem()
    {
        Assert.That(new Career(Settings, Races).GetPrize(Races[0]), Is.EqualTo(1000));
        Assert.That(new Career(Settings, Races, respect: 500).GetPrize(Races[0]), Is.EqualTo(1500));
        Assert.That(new Career(Settings, Races, respect: 9000).GetPrize(Races[0]), Is.EqualTo(2000));

        var career = new Career(Settings, Races);
        career.WinRace(Races[0]);
        Assert.That(career.Money.Tonight, Is.EqualTo(1000));
        career.WinRace(Races[0]);
        Assert.That(career.Money.Tonight, Is.EqualTo(1500));
        Assert.That(career.WonRaces, Is.EqualTo(new[] { "A" }));
        Assert.That(career.ChangeCount, Is.EqualTo(1));
    }

    [Test]
    public void AZoneBelongsToWhoeverHasWonAllOfItsRaces()
    {
        var career = new Career(Settings, Races, wonRaces: ["C"]);
        Assert.That(career.Owns(BlockStyle.Neon));
        Assert.That(career.Owns(BlockStyle.Villas), Is.False, "There is nothing to win.");
        Assert.That(career.OwnedZoneCount, Is.EqualTo(1));

        career.WinRace(Races[0]);
        Assert.That(career.Owns(BlockStyle.Harbor), Is.False);
        Assert.That(career.GetMissingRaceCount(BlockStyle.Harbor), Is.EqualTo(1));
        Assert.That(career.TakenZone, Is.Null);
        Assert.That(career.IsMaraUnlocked, Is.False);

        career.WinRace(Races[1]);
        Assert.That(career.Owns(BlockStyle.Harbor));
        Assert.That(career.TakenZone, Is.EqualTo(BlockStyle.Harbor));
        Assert.That(career.IsMaraUnlocked);
    }

    [Test]
    public void WhoeverHasBeatenMaraOwnsEverything()
    {
        var career = new Career(Settings, Races);
        career.BeatMara();
        career.BeatMara();

        Assert.That(career.OwnedZoneCount, Is.EqualTo(Enum.GetValues<BlockStyle>().Length));
        Assert.That(career.GetMissingRaceCount(BlockStyle.Harbor), Is.Zero);
        Assert.That(career.ChangeCount, Is.EqualTo(1));
        Assert.That(new Career(Settings, Races, hasBeatenMara: true).Owns(BlockStyle.Villas));
    }

    private static StreetRacePlan CreateRace(
        string name, BlockStyle zone, TuningPart unlocks = TuningPart.Engine) => new()
    {
        Name = name,
        Kind = StreetRaceKind.Sprint,
        Zone = zone,
        Prize = 1000,
        Unlocks = unlocks,
        Points = []
    };
}
