using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Duels against Mara in the shipped canyon.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class BossTests
{
    private const int StepsPerSecond = 240;

    private static readonly TrackData Track = RacingGame.Track.CreateCanyon().Files.Load();
    private static readonly Road Canyon = new(Track.Points);
    private static readonly HeightField Terrain =
        TerrainFitting.Fit(Track.Terrain, Canyon, new StreetNetwork(Track.Streets!));

    [Test]
    public void SheOnlyAcceptsEnoughRespect()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock - 1);
        game.DriveToMara();
        Assert.That(game.Boss.IsPlayerClose);
        Assert.That(game.Boss.TryContinue(), Is.False);
        Assert.That(game.Race.Duel, Is.Null);

        game = new Game(TestData.RespectSettings.MaraUnlock);
        Assert.That(game.Boss.TryContinue(), Is.False, "The player is still at the top.");
        game.DriveToMara();
        Assert.That(game.Boss.TryContinue());
        Assert.That(game.Race.Duel, Is.Not.Null);
        Assert.That(
            (game.Player.Body.Pose.Position - Canyon.Samples[0].Center).Length(),
            Is.LessThan(50f),
            "The duel starts at the top.");
    }

    [Test]
    public void HerCarAcceptsNoDuelAsTheOpponentOfASprint()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock);
        game.Mara.Reset(Canyon.Samples[5].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        game.Player.Reset(Canyon.Samples[0].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);

        Assert.That(game.Boss.IsPlayerClose, Is.False);
        Assert.That(game.Boss.TryContinue(), Is.False);
    }

    [Test]
    public void SheWaitsUntilSomebodyChallengesHer()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock);
        game.Player.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        game.Run(seconds: 5f);

        Assert.That((game.Mara.Body.Pose.Position - game.Boss.Position).Length(), Is.LessThan(1f));
        Assert.That(
            Vector3.Transform(Vector3.UnitY, game.Mara.Body.Pose.Orientation).Y,
            Is.GreaterThan(0.95f),
            "She stands level.");
    }

    [Test]
    public void AWonDuelMakesTheQuarterYours()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock);
        game.DriveToMara();
        game.Boss.TryContinue();
        game.Run(TestData.DuelSettings.CountdownTime + 1f);
        Assert.That(game.Respect.HasBeatenMara, Is.False);

        // She falls off the road.
        var below = game.Mara.Body.Pose.Position + Vector3.UnitY * -60f;
        game.Mara.Reset(new Pose(below, Quaternion.Identity), Vector3.Zero);
        game.Run(seconds: 0.1f);
        Assert.That(game.Race.Duel, Is.Not.Null);
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Finished));
        Assert.That(game.Respect.HasBeatenMara);
    }

    [Test]
    public void ALostDuelChangesNothingAndCanBeRepeatedAtOnce()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock);
        game.DriveToMara();
        game.Boss.TryContinue();

        // The player does not drive.
        game.Run(seconds: 60f);
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Finished));
        Assert.That(game.Respect.HasBeatenMara, Is.False);

        Assert.That(game.Boss.TryContinue());
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Countdown));
    }

    [Test]
    public void SheReturnsWhenThePlayerGivesUp()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock);
        game.DriveToMara();
        game.Boss.TryContinue();
        game.Run(TestData.DuelSettings.CountdownTime + 3f);
        game.Boss.TryContinue();

        Assert.That(game.Race.Duel, Is.Null);
        Assert.That((game.Mara.Body.Pose.Position - game.Boss.Position).Length(), Is.LessThan(1f));
    }

    [Test]
    public void ADuelCanStartAgainAndEndAtAnyTime()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock);
        game.DriveToMara();
        game.Boss.TryContinue();
        game.Run(TestData.DuelSettings.CountdownTime + 3f);

        game.Race.Restart();
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Countdown));
        Assert.That((game.Player.Body.Pose.Position - Canyon.Samples[0].Center).Length(), Is.LessThan(50f));

        game.Boss.GiveUp();
        Assert.That(game.Race.Duel, Is.Null);
        Assert.That((game.Mara.Body.Pose.Position - game.Boss.Position).Length(), Is.LessThan(1f));
        Assert.That(game.Respect.HasBeatenMara, Is.False);
    }

    [Test]
    public void SheIsFasterThanTheOldOpponentAndStaysOnTheRoad()
    {
        var old = DriveDown(TestData.DriverSettings);
        var mara = DriveDown(TestData.MaraSettings);
        TestContext.Out.WriteLine($"old {old:F1} s, Mara {mara:F1} s");

        Assert.That(mara, Is.LessThan(old - 2f));
    }

    [Test]
    public void SheStaysOnTheRoadUnderPressure()
    {
        var game = new Game(TestData.RespectSettings.MaraUnlock);
        game.DriveToMara();
        game.Boss.TryContinue();
        var settings = TestData.DriverSettings with { GripUse = 0.98f };
        var driver = new Driver(game.Player, new RacingLine(Canyon, TestData.CarSettings, settings));
        var closeSteps = 0;

        for (var i = 0; i < 200 * StepsPerSecond && game.Race.Duel!.Phase != DuelPhase.Intermission; i++)
        {
            driver.Update(DriverOrder.FollowLine);
            game.Run(1f / StepsPerSecond);
            closeSteps += MathF.Abs(game.Race.Duel!.Gap) < 30f ? 1 : 0;
            Assert.That(game.Race.Duel!.Phase, Is.Not.EqualTo(DuelPhase.Finished), $"{game.Race.Duel.Decision}");
        }

        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Intermission));
        Assert.That(closeSteps, Is.GreaterThan(60 * StepsPerSecond), "The player has to stay close.");
    }

    /// <returns>The time in seconds from the start to the finish.</returns>
    private static float DriveDown(DriverSettings settings)
    {
        // Nobody helps or disturbs her.
        var game = new Game(TestData.RespectSettings.MaraUnlock, settings with { RubberBand = 0f, Aggression = 0f });
        game.Mara.Reset(Canyon.Samples[35].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        var line = new RacingLine(Canyon, TestData.CarSettings, settings);
        var driver = new Opponent(game.Mara, game.Player, line, settings with { RubberBand = 0f, Aggression = 0f });
        var steps = 0;

        while (driver.Tracker.Closest < game.Race.FinishSample)
        {
            driver.Update();
            game.World.Step();
            Assert.That(++steps, Is.LessThan(400 * StepsPerSecond), $"Sample {driver.Tracker.Closest}");
            Assert.That(driver.Tracker.IsBelowRoad, Is.False, $"She fell at sample {driver.Tracker.Closest}");
        }

        return (float)steps / StepsPerSecond;
    }

    private sealed class Game
    {
        // Every test needs its own meshes, because their queries are not thread-safe.
        public Game(int savedRespect, DriverSettings? settings = null)
        {
            var top = new VehicleStart(
                TestData.CarSettings, Canyon.Samples[10].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
            World = new GameWorld(
                [],
                [top, top],
                [],
                [RoadProfile.CreateCollision(Canyon)],
                Terrain,
                BreakableRails.CreateParts(Canyon),
                TestData.BarrierSettings);
            Race = new Race(
                Canyon, World, Player, Mara, settings ?? TestData.MaraSettings, TestData.DuelSettings);
            Respect = new Respect(TestData.RespectSettings, savedRespect);
            Boss = new Boss(Canyon, Race, Player, Mara, Respect);
        }

        public GameWorld World { get; }

        public Race Race { get; }

        public Respect Respect { get; }

        public Boss Boss { get; }

        public Vehicle Player => World.Vehicles[0];

        public Vehicle Mara => World.Vehicles[1];

        public void DriveToMara()
        {
            var pose = Canyon.Samples[Canyon.FindClosestSample(Boss.Position) - 8].GetPose(Vehicle.RecoveryHeight);
            Player.Reset(pose, Vector3.Zero);
        }

        public void Run(float seconds)
        {
            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                Boss.Step();
                World.Step();
            }
        }
    }
}
