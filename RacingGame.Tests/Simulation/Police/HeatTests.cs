using NUnit.Framework;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;

namespace RacingGame.Tests.Simulation.Police;

public sealed class HeatTests
{
    private static readonly PoliceSettings Settings = TestData.PoliceSettings with { HeatTime = 10f, MaxCars = 5 };

    [TestCase(9f, 1, 1, false)]
    [TestCase(11f, 2, 3, true)]
    [TestCase(21f, 3, 4, true)]
    [TestCase(31f, 4, 5, true)]
    [TestCase(300f, 4, 5, true)]
    public void EveryLevelBringsMoreCarsAndRammingFromTheSecondOne(
        float seconds, int level, int carCount, bool canRam)
    {
        var heat = new Heat(Settings);
        Step(heat, PursuitState.Chase, seconds);

        Assert.That((heat.Level, heat.CarCount, heat.CanRam), Is.EqualTo((level, carCount, canRam)));
        Assert.That(heat.Progress, Is.InRange(0f, 1f));

        heat.Reset();
        Assert.That(heat.Level, Is.EqualTo(1));
    }

    [Test]
    public void EveryWreckRaisesTheHeatUpToTheLastLevel()
    {
        var heat = new Heat(Settings with { HeatPerWreck = 0.5f });
        heat.AddWreck();
        Assert.That((heat.Level, heat.Progress), Is.EqualTo((1, 0.5f)));

        heat.AddWreck();
        Assert.That(heat.Level, Is.EqualTo(2));

        for (var i = 0; i < 20; i++)
        {
            heat.AddWreck();
        }

        Assert.That(heat.Level, Is.EqualTo(Heat.MaxLevel));
    }

    [Test]
    public void HidingDoesNotRaiseTheHeat()
    {
        var heat = new Heat(Settings);
        Step(heat, PursuitState.Search, seconds: 60f);

        Assert.That(heat.Level, Is.EqualTo(1));
    }

    private static void Step(Heat heat, PursuitState state, float seconds)
    {
        for (var i = 0; i < seconds / PhysicsWorld.TimeStep; i++)
        {
            heat.Step(state);
        }
    }
}
