using NUnit.Framework;
using RacingGame.Simulation.Progress;

namespace RacingGame.Tests.Simulation.Progress;

public sealed class RespectTests
{
    private static readonly RespectSettings Settings = new()
    {
        EscapePerHeatLevel = 100,
        Wreck = 50,
        NearMiss = 5,
        Sprint = 300,
        MaraUnlock = 250,
        HideoutX = 0f,
        HideoutZ = 0f
    };

    [Test]
    public void BiggerRisksBringMoreRespect()
    {
        var respect = new Respect(Settings, saved: 0);
        respect.AddNearMiss();
        respect.AddWreck();
        respect.AddEscape(heatLevel: 3);

        Assert.That(respect.Tonight, Is.EqualTo(355));
        Assert.That(respect.LastGain, Is.EqualTo(355));
        Assert.That(respect.Saved, Is.Zero);
    }

    [Test]
    public void OnlyTheRespectOfTheNightGetsLost()
    {
        var respect = new Respect(Settings, saved: 200);
        respect.AddWreck();
        respect.LoseTonight();

        Assert.That(respect.Tonight, Is.Zero);
        Assert.That(respect.Saved, Is.EqualTo(200));
        Assert.That(respect.HasNewGain, Is.False);
    }

    [Test]
    public void SavedRespectAddsUp()
    {
        var respect = new Respect(Settings, saved: 200);
        respect.AddWreck();
        respect.Save();
        respect.LoseTonight();
        Assert.That(respect.Saved, Is.EqualTo(250));
        Assert.That(respect.Tonight, Is.Zero);
        Assert.That(respect.HasJustSaved);
    }

    [Test]
    public void OnlySavedRespectUnlocksMara()
    {
        var respect = new Respect(Settings, saved: 200);
        respect.AddWreck();
        Assert.That(respect.IsMaraUnlocked, Is.False);

        respect.Save();
        Assert.That(respect.IsMaraUnlocked);
    }

    [Test]
    public void ThereIsNoMessageWithoutAnythingToSave()
    {
        var respect = new Respect(Settings, saved: 200);
        respect.Save();

        Assert.That(respect.HasJustSaved, Is.False);
    }
}
