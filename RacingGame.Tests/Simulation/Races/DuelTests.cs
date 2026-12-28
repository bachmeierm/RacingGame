using NUnit.Framework;
using RacingGame.Simulation.Races;

namespace RacingGame.Tests.Simulation.Races;

public sealed class DuelTests
{
    private const int StepsPerSecond = 240;

    private static readonly DuelSettings Settings = new()
    {
        PointsPerSecond = 100f,
        ScoringDistance = 100f,
        PassingTime = 10f,
        MaxDistance = 200f,
        LeftBehindTime = 10f,
        CountdownTime = 3f,
        FinishBeforeEnd = 150f
    };

    [Test]
    public void TheRaceStartsAfterTheCountdown()
    {
        var duel = new Duel(Settings);

        Run(duel, seconds: 2.9f, lead: -10f);
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Countdown));
        Assert.That(duel.Points, Is.Zero);

        Run(duel, seconds: 0.2f, lead: -10f);
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Racing));
    }

    [Test]
    public void TheChaserWinsMorePointsWhenCloser()
    {
        Assert.That(GetPoints(lead: 0f), Is.EqualTo(500f).Within(1f));
        Assert.That(GetPoints(lead: -10f), Is.EqualTo(405f).Within(1f));
        Assert.That(GetPoints(lead: -50f), Is.EqualTo(125f).Within(1f));
        Assert.That(GetPoints(lead: -100f), Is.Zero);

        static float GetPoints(float lead)
        {
            var duel = CreateFirstRound();
            Run(duel, seconds: 5f, lead);
            return duel.Points;
        }
    }

    [Test]
    public void ThePlayerWinsWithPointsLeftAtTheEndOfTheSecondRound()
    {
        var duel = CreateSecondRound();
        var before = duel.Points;
        Run(duel, seconds: 2f, lead: 20f);
        Assert.That(duel.Points, Is.LessThan(before));

        duel.Step(new DuelSituation(Lead: 20f, HasFinished: true, false, false));

        AssertEnd(duel, hasWon: true, DuelDecision.Points);
    }

    [Test]
    public void ThePlayerLosesWithoutPoints()
    {
        var duel = CreateSecondRound();
        Run(duel, seconds: 30f, lead: 1f);

        AssertEnd(duel, hasWon: false, DuelDecision.Points);
        Assert.That(duel.Points, Is.Zero);
    }

    [TestCase(1, true)]
    [TestCase(2, false)]
    public void AChaserWhoStaysAheadWins(int round, bool playerWins)
    {
        var duel = CreateRound(round);
        var ahead = round == 1 ? 5f : -5f;

        // Falling back in between starts the time again.
        Run(duel, seconds: 6f, ahead);
        Run(duel, seconds: 0.1f, -ahead);
        Run(duel, seconds: 9f, ahead);
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Racing));

        Run(duel, seconds: 1.1f, ahead);
        AssertEnd(duel, playerWins, DuelDecision.Passed);
    }

    [TestCase(1, false)]
    [TestCase(2, true)]
    public void AChaserWhoIsLeftBehindLoses(int round, bool playerWins)
    {
        var duel = CreateRound(round);
        var farApart = round == 1 ? -201f : 201f;

        Run(duel, seconds: 9.9f, farApart);
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Racing));

        Run(duel, seconds: 0.2f, farApart);
        AssertEnd(duel, playerWins, DuelDecision.LeftBehind);
    }

    [Test]
    public void WhoFallsLoses([Values(1, 2)] int round, [Values] bool playerFalls)
    {
        var duel = CreateRound(round);

        duel.Step(new DuelSituation(Lead: round == 1 ? -20f : 20f, false, playerFalls, !playerFalls));

        AssertEnd(duel, hasWon: !playerFalls, DuelDecision.Fell);
    }

    [Test]
    public void NothingChangesAfterTheEnd()
    {
        var duel = CreateFirstRound();
        duel.Step(new DuelSituation(Lead: -20f, false, HasPlayerFallen: true, false));
        var points = duel.Points;

        Run(duel, seconds: 20f, lead: 5f);

        AssertEnd(duel, hasWon: false, DuelDecision.Fell);
        Assert.That(duel.Points, Is.EqualTo(points));
    }

    private static Duel CreateRound(int round) => round == 1 ? CreateFirstRound() : CreateSecondRound();

    private static Duel CreateFirstRound()
    {
        var duel = new Duel(Settings);
        Run(duel, seconds: 3f, lead: -20f);
        duel.Step(new DuelSituation(Lead: -200f, false, false, false));
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Racing));

        return duel;
    }

    /// <returns>A second round that starts with about 2000 points.</returns>
    private static Duel CreateSecondRound()
    {
        var duel = CreateFirstRound();
        Run(duel, seconds: 20f, lead: 0f);
        duel.Step(new DuelSituation(Lead: -20f, HasFinished: true, false, false));
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Intermission));

        duel.StartSecondRound();
        Run(duel, seconds: 3f, lead: 20f);
        duel.Step(new DuelSituation(Lead: 200f, false, false, false));
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Racing));

        return duel;
    }

    private static void Run(Duel duel, float seconds, float lead)
    {
        for (var i = 0; i < (int)MathF.Round(seconds * StepsPerSecond); i++)
        {
            duel.Step(new DuelSituation(lead, false, false, false));
        }
    }

    private static void AssertEnd(Duel duel, bool hasWon, DuelDecision decision)
    {
        Assert.That(duel.Phase, Is.EqualTo(DuelPhase.Finished));
        Assert.That(duel.HasWon, Is.EqualTo(hasWon));
        Assert.That(duel.Decision, Is.EqualTo(decision));
    }
}
