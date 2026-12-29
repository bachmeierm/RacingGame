using System.Numerics;
using NUnit.Framework;
using RacingGame.Effects;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Game;

/// <summary>Plays the duel in the shipped canyon. Another driver takes the part of the player.</summary>
public sealed class CanyonDuelTests
{
    private const int StepsPerSecond = 240;

    private Road road = null!;
    private GameScene scene = null!;
    private Race race = null!;
    private Driver player = null!;

    [SetUp]
    public void SetUp()
    {
        var track = Track.CreateCanyon().Files.Load();
        road = new Road(track.Points);
        var streets = new StreetNetwork(track.Streets!);
        var terrain = TerrainFitting.Fit(track.Terrain, road, streets);
        var driverSettings = TestData.DriverSettings with { MistakesPerMinute = 0f };
        scene = new GameScene(
            TestData.CarSettings,
            TestData.BarrierSettings,
            road,
            terrain,
            new SceneObjects(),
            StandingObject.Place(track.Roadside, road, terrain),
            PlacedNature.Place(track.Nature, new RoadClearance(road, terrain, streets), terrain),
            streets,
            buildings: [],
            road.Samples[300].GetPose(height: 0.5f),
            TestData.ExhaustSettings,
            driverSettings,
            TestData.DuelSettings,
            TestData.TorchSettings);
        race = scene.Race!;
        player = new Driver(scene.Player, new RacingLine(road, TestData.CarSettings, driverSettings));
    }

    [Test]
    public void ADuelHasTwoRoundsWithChangedRolesAndADecision()
    {
        Assert.That(race.Continue(), Is.True);
        Assert.That(GetLead(), Is.Negative);
        RunUntil(DuelPhase.Racing, seconds: 4f);
        RunUntil(DuelPhase.Intermission, seconds: 200f);

        var points = race.Duel!.Points;
        Assert.That(points, Is.Positive);
        Assert.That(race.Duel.HasReachedFinish, Is.True);
        var surge = CountFinishParticles();
        TestContext.Out.WriteLine($"{points:F0} points in the first round.");

        // The cars stop between finish and end of the road.
        Run(seconds: 10f);
        Assert.That(surge, Is.GreaterThan(CountFinishParticles() * 1.4f));
        Assert.That(scene.Player.Body.LinearVelocity.Length(), Is.LessThan(0.5f));
        Assert.That(scene.World.Vehicles[1].Body.LinearVelocity.Length(), Is.LessThan(0.5f));
        Assert.That(scene.TryRecoverPlayer(), Is.False);

        Assert.That(race.Continue(), Is.True);
        Assert.That(GetLead(), Is.Positive);
        Assert.That(race.Duel!.Points, Is.EqualTo(points));
        RunUntil(DuelPhase.Finished, seconds: 200f);
        TestContext.Out.WriteLine(
            $"{race.Duel.Points:F0} points left, {race.Duel.Decision}, won: {race.Duel.HasWon}, " +
            $"{race.RemainingDistance:F0} m to go.");
    }

    /// <returns>How many particles the torches at the finish create in a quarter of a second.</returns>
    private int CountFinishParticles()
    {
        var finish = road.Samples[race.FinishSample].Center;
        var particles = new ParticleSystem();

        for (var i = 0; i < StepsPerSecond / 4; i++)
        {
            scene.Torches!.Step(particles, finish);
        }

        return particles.CreateInstances(finish).Length;
    }

    [Test]
    public void DuringTheCountdownNobodyMoves()
    {
        race.Continue();
        var start = scene.Player.Body.Pose.Position;
        var opponentStart = scene.World.Vehicles[1].Body.Pose.Position;
        Run(seconds: 2.5f);

        // The cars only drop onto their wheels.
        Assert.That((scene.Player.Body.Pose.Position - start).Length(), Is.LessThan(0.5f));
        Assert.That((scene.World.Vehicles[1].Body.Pose.Position - opponentStart).Length(), Is.LessThan(0.5f));
    }

    [Test]
    public void ARecoveryDuringARoundCostsTimeButNotTheDuel()
    {
        race.Continue();
        RunUntil(DuelPhase.Racing, seconds: 4f);
        Run(seconds: 5f);
        var opponentVelocity = scene.World.Vehicles[1].Body.LinearVelocity;
        Assert.That(opponentVelocity.Length(), Is.GreaterThan(5f));

        Assert.That(scene.TryRecoverPlayer(), Is.True);

        Assert.That(scene.Player.Body.LinearVelocity, Is.EqualTo(Vector3.Zero));
        Assert.That(scene.World.Vehicles[1].Body.LinearVelocity, Is.EqualTo(opponentVelocity));
        Assert.That(race.Duel, Is.Not.Null);
    }

    [Test]
    public void APlayerWhoFallsLosesAndCanDriveFreelyAfterwards()
    {
        race.Continue();
        RunUntil(DuelPhase.Racing, seconds: 4f);
        Run(seconds: 2f);
        var pose = scene.Player.Body.Pose;
        scene.Player.Reset(pose with { Position = pose.Position + new Vector3(0f, -5f, 0f) }, Vector3.Zero);
        scene.Step();

        Assert.That(race.Duel!.Phase, Is.EqualTo(DuelPhase.Finished));
        Assert.That(race.Duel.HasWon, Is.False);
        Assert.That(race.Duel.Decision, Is.EqualTo(DuelDecision.Fell));

        Assert.That(scene.TryRecoverPlayer(), Is.True);
        Assert.That(race.Duel, Is.Null);
    }

    [Test]
    public void ARunningDuelDoesNotAllocate()
    {
        race.Continue();
        RunUntil(DuelPhase.Racing, seconds: 4f);
        Run(seconds: 1f);

        var allocated = Allocations.StartMeasuring();
        Run(seconds: 1f);

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    [Test]
    public void ContinuingDuringARoundGivesUp()
    {
        race.Continue();
        RunUntil(DuelPhase.Racing, seconds: 4f);
        race.Continue();

        Assert.That(race.Duel, Is.Null);
    }

    /// <returns>How far the player is ahead of the opponent along the road in samples.</returns>
    private int GetLead()
    {
        var opponent = new Driver(scene.World.Vehicles[1], player.Tracker.Line);
        player.Tracker.Find();

        return player.Closest - opponent.Closest;
    }

    private void Run(float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            Step();
        }
    }

    private void RunUntil(DuelPhase phase, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond && race.Duel!.Phase != phase; i++)
        {
            Step();
        }

        Assert.That(race.Duel!.Phase, Is.EqualTo(phase));
    }

    private void Step()
    {
        player.Update(DriverOrder.FollowLine);
        scene.Step();
    }
}
