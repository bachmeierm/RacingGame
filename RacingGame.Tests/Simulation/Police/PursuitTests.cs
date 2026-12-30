using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;

namespace RacingGame.Tests.Simulation.Police;

public sealed class PursuitTests
{
    private static readonly PoliceSettings Settings = new()
    {
        SpeedingKmh = 90f,
        RammingKmh = 3f,
        HeatTime = 40f,
        HeatPerWreck = 0.5f,
        RoadBlockInterval = 25f,
        SuvMass = 1.7f,
        FlatTireGrip = 0.65f,
        FlatTireResistance = 0.15f,
        MaxCars = 5,
        RamSpeedKmh = 18f,
        MaxSpeedKmh = 230f,
        EnginePower = 1f,
        GripUse = 0.8f,
        MinDistance = 120f,
        MaxDistance = 400f,
        SightDistance = 120f,
        MemoryTime = 1.5f,
        CaughtTime = 3f,
        CaughtDistance = 7f,
        CaughtSpeedKmh = 5f,
        EscapeTime = 10f,
        EscapeTimePerHeatLevel = 8f,
        HidingFactor = 4f,
        EscapeDistance = 200f
    };

    private static readonly PoliceObservation Chased = new(
        IsSeen: true, HasOffended: false, Distance: 30f, Speed: 30f, new WorldPosition(1, 2, 3));

    private static readonly PoliceObservation Held = Chased with { Distance = 5f, Speed = 0.5f, IsInReach = true };
    private static readonly PoliceObservation Away = Chased with { IsSeen = false, Distance = 201f };

    [TestCase(true, true, PursuitEvent.Started)]
    [TestCase(true, false, PursuitEvent.None)]
    [TestCase(false, true, PursuitEvent.None)]
    public void OnlyAnOffenseThatIsSeenStartsAPursuit(bool isSeen, bool hasOffended, PursuitEvent expected)
    {
        var pursuit = new Pursuit(Settings);

        Assert.That(pursuit.Step(Chased with { IsSeen = isSeen, HasOffended = hasOffended }, heatLevel: 1), Is.EqualTo(expected));
        Assert.That(pursuit.State == PursuitState.Chase, Is.EqualTo(expected == PursuitEvent.Started));
    }

    [Test]
    public void WhoIsHiddenEscapesSoonerEvenCloseToThePolice()
    {
        var hidden = Chased with { IsSeen = false, IsHidden = true };
        var pursuit = Start();
        var seconds = Settings.MemoryTime + Settings.EscapeTime / Settings.HidingFactor;

        Assert.That(Step(pursuit, hidden, seconds - 0.1f), Is.EqualTo(PursuitEvent.None));
        Assert.That(pursuit.IsHidden);
        Assert.That(Step(pursuit, hidden, 0.2f), Is.EqualTo(PursuitEvent.Escaped));
        Assert.That(pursuit.IsHidden, Is.False);

        Assert.That(Step(Start(), hidden with { IsSeen = true }, 60f), Is.EqualTo(PursuitEvent.None));
        Assert.That(Step(Start(), hidden with { IsHidden = false }, 60f), Is.EqualTo(PursuitEvent.None));
    }

    [Test]
    public void StandingNextToThePoliceForThreeSecondsMeansCaught()
    {
        var pursuit = Start();

        Assert.That(Step(pursuit, Held, 2.9f), Is.EqualTo(PursuitEvent.None));
        Assert.That(Step(pursuit, Held, 0.2f), Is.EqualTo(PursuitEvent.Caught));
        Assert.That(pursuit.State, Is.EqualTo(PursuitState.None));
    }

    [TestCase(5f, 10f)]
    [TestCase(20f, 0f)]
    public void WhoMovesOrHasSpaceIsNotCaught(float distance, float speed)
    {
        var pursuit = Start();

        Step(pursuit, Held, 2.9f);
        Step(pursuit, Chased with { Distance = distance, Speed = speed }, 0.1f);
        Assert.That(Step(pursuit, Held, 2.9f), Is.EqualTo(PursuitEvent.None));
    }

    [Test]
    public void BeingFarAwayForTenSecondsMeansEscaped()
    {
        var pursuit = Start();

        Assert.That(Step(pursuit, Away, 9.9f), Is.EqualTo(PursuitEvent.None));
        Assert.That(Step(pursuit, Away, 0.2f), Is.EqualTo(PursuitEvent.Escaped));
        Assert.That(pursuit.State, Is.EqualTo(PursuitState.None));
    }

    [TestCase(2, 18f)]
    [TestCase(4, 34f)]
    public void TheEscapeTakesLongerWithMoreHeatAndIsAlwaysShorterInAHidingPlace(int heatLevel, float seconds)
    {
        var pursuit = Start();
        Assert.That(Step(pursuit, Away, seconds - 0.1f, heatLevel), Is.EqualTo(PursuitEvent.None));
        Assert.That(Step(pursuit, Away, 0.2f, heatLevel), Is.EqualTo(PursuitEvent.Escaped));

        // The hiding place only counts once the police has lost sight.
        var hidden = Away with { IsHidden = true, Distance = 30f };
        var hiddenSeconds = Settings.MemoryTime + seconds / Settings.HidingFactor;
        pursuit = Start();
        Assert.That(Step(pursuit, hidden, hiddenSeconds - 0.1f, heatLevel), Is.EqualTo(PursuitEvent.None));
        Assert.That(Step(pursuit, hidden, 0.2f, heatLevel), Is.EqualTo(PursuitEvent.Escaped));
    }

    [Test]
    public void BeingSeenAgainStartsTheEscapeFromTheBeginning()
    {
        var pursuit = Start();

        Step(pursuit, Away, 9.9f);
        Step(pursuit, Chased, 0.1f);
        Assert.That(Step(pursuit, Away, 9.9f), Is.EqualTo(PursuitEvent.None));
    }

    [Test]
    public void ComingCloseUnseenOnlyPausesTheEscape()
    {
        var pursuit = Start();

        Step(pursuit, Away, 9.9f);
        Assert.That(Step(pursuit, Away with { Distance = 199f }, 5f), Is.EqualTo(PursuitEvent.None));
        Assert.That(Step(pursuit, Away, 0.2f), Is.EqualTo(PursuitEvent.Escaped));
    }

    [Test]
    public void WithoutSightThePoliceSearchesWhereItSawThePlayerLast()
    {
        var pursuit = Start();
        var known = new WorldPosition(10, 0, 0);
        var hidden = Chased with { IsSeen = false, Position = known };

        Step(pursuit, hidden, 1.4f);
        Assert.That(pursuit.State, Is.EqualTo(PursuitState.Chase));
        Step(pursuit, hidden with { Position = new WorldPosition(99, 0, 0) }, 0.2f);
        Step(pursuit, hidden with { Position = new WorldPosition(500, 0, 0) }, 5f);
        Assert.That(pursuit.State, Is.EqualTo(PursuitState.Search));
        Assert.That(pursuit.LastKnownPosition.X, Is.LessThan(100.0));

        Step(pursuit, Chased, 0.1f);
        Assert.That(pursuit.State, Is.EqualTo(PursuitState.Chase));
        Assert.That(pursuit.LastKnownPosition, Is.EqualTo(Chased.Position));
    }

    private static Pursuit Start()
    {
        var pursuit = new Pursuit(Settings);
        pursuit.Step(Chased with { HasOffended = true }, heatLevel: 1);
        return pursuit;
    }

    /// <returns>The last event other than <see cref="PursuitEvent.None"/>.</returns>
    private static PursuitEvent Step(Pursuit pursuit, PoliceObservation observation, float seconds, int heatLevel = 1)
    {
        var result = PursuitEvent.None;

        for (var i = 0; i < (int)MathF.Round(seconds / PhysicsWorld.TimeStep); i++)
        {
            var change = pursuit.Step(observation, heatLevel);
            result = change == PursuitEvent.None ? result : change;
        }

        return result;
    }
}
