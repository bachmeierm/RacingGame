using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Races through the shipped quarter.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class SprintTests
{
    private const int StepsPerSecond = 240;

    private static readonly TrackData Track = RacingGame.Track.CreateCanyon().Files.Load();
    private static readonly Road Canyon = new(Track.Points);
    private static readonly StreetNetwork Streets = new(Track.Streets!);
    private static readonly RoadMap Map = new(Streets, Canyon);
    private static readonly SprintCourse Course = new(Map, TestData.SprintPoints);

    [Test]
    public void TheCourseLeadsThroughSeveralParts()
    {
        TestContext.Out.WriteLine($"{Course.Length:F0} m");
        Assert.That(Course.Length, Is.InRange(2000f, 6000f));

        for (var i = 1; i < Course.Gates.Length; i++)
        {
            Assert.That(
                Course.GetRemaining(Course.Gates[i].Pose.Position, i),
                Is.LessThan(Course.GetRemaining(Course.Gates[i - 1].Pose.Position, i - 1)));
        }
    }

    [Test]
    public void TheOpponentReachesTheFinishThroughTheTraffic([Values(1, 2, 4, 30)] int seed)
    {
        // Without a jam, it takes 150 seconds. The last two seeds contain one.
        var game = new Game(seed);
        game.Start();
        var seconds = game.RunUntilFinished(maxSeconds: 200f);
        TestContext.Out.WriteLine($"{seconds:F0} s, {Course.Length / seconds * 3.6f:F0} km/h");

        // The player has not moved.
        Assert.That(game.Race.Current!.HasWon, Is.False);
    }

    [Test]
    public void AnOpponentWhoMissesAGateComesBack()
    {
        var game = new Game(seed: 1);
        game.Start();
        game.Skip(SprintPhase.Countdown);
        var gate = Course.Gates[1].Place;
        game.Opponent.Reset(
            Map.Ways[gate.Way].GetSample(gate.Sample + 20).GetPose(Vehicle.RecoveryHeight), Vector3.Zero);

        for (var i = 0; i < 30 * StepsPerSecond && game.Race.Current!.OpponentGate == 1; i++)
        {
            game.Step();
        }

        Assert.That(game.Race.Current!.OpponentGate, Is.EqualTo(2));
    }

    [Test]
    public void ThePlayerWinsByPassingAllGatesFirst()
    {
        var game = new Game(seed: 1);
        game.Start();
        game.Skip(SprintPhase.Countdown);
        Assert.That(game.JumpTo(gate: 2), Is.False);
        Assert.That(game.Race.Current!.PlayerGate, Is.EqualTo(1), "Skipping a gate does not count.");

        for (var i = 1; i < Course.Gates.Length - 1; i++)
        {
            Assert.That(game.JumpTo(i), Is.False);
            Assert.That(game.Race.Current.PlayerGate, Is.EqualTo(i + 1));
        }

        Assert.That(game.Race.Current.Lead, Is.GreaterThan(100f));
        Assert.That(game.JumpTo(Course.Gates.Length - 1), Is.True);
        Assert.That(game.Race.Current.HasWon);
        Assert.That(game.Race.Step(), Is.False, "A win only counts once.");
    }

    [Test]
    public void NobodyDrivesDuringTheCountdown()
    {
        var game = new Game(seed: 1);
        game.Start();
        var positions = (game.Player.Body.Pose.Position, game.Opponent.Body.Pose.Position);
        game.Skip(SprintPhase.Countdown, new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f));

        Assert.That((game.Player.Body.Pose.Position - positions.Item1).Length(), Is.LessThan(1f));
        Assert.That((game.Opponent.Body.Pose.Position - positions.Item2).Length(), Is.LessThan(1f));
    }

    [Test]
    public void ARaceOnlyStartsAtTheStart()
    {
        var game = new Game(seed: 1);
        game.Player.Reset(Streets.GetStartPose(), Vector3.Zero);

        Assert.That(game.Race.TryStart(), Is.False);
        Assert.That(game.Race.UsesOpponent, Is.False);
    }

    [Test]
    public void ARunningRaceStartsAgain()
    {
        var game = new Game(seed: 1);
        Assert.That(game.Race.CanRestart, Is.False);
        game.Start();
        game.Skip(SprintPhase.Countdown, new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f));

        for (var i = 0; i < 1200; i++)
        {
            game.Step(new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f));
        }

        game.Race.Restart();

        Assert.That(game.Race.Current!.Phase, Is.EqualTo(SprintPhase.Countdown));
        Assert.That(game.Race.Current.PlayerGate, Is.EqualTo(1));
        var start = game.Race.Course.Gates[0].Pose.Position;
        Assert.That((game.Player.Body.Pose.Position - start).Length(), Is.LessThan(10f));
        Assert.That((game.Opponent.Body.Pose.Position - start).Length(), Is.LessThan(10f));
    }

    [Test]
    public void TheOpponentLeavesOutOfSightAfterTheRace()
    {
        var game = new Game(seed: 1);
        game.Start();
        game.Skip(SprintPhase.Countdown);
        game.Race.Current!.Lose();

        for (var i = 0; i < 180 * StepsPerSecond && game.Race.UsesOpponent; i++)
        {
            game.Step();
        }

        Assert.That(game.Race.UsesOpponent, Is.False);
        Assert.That(game.Race.Current, Is.Null);
        Assert.That(
            Visibility.CanSee(game.World, game.Player.Body.Pose.Position, game.Opponent.Body.Pose.Position), Is.False);
    }

    [Test]
    public void ARaceDoesNotAllocate()
    {
        var game = new Game(seed: 1);
        game.Start();
        game.Skip(SprintPhase.Countdown);

        for (var i = 0; i < 5 * StepsPerSecond; i++)
        {
            game.Step();
        }

        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < 20 * StepsPerSecond; i++)
        {
            game.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    private sealed class Game
    {
        private readonly CityTraffic traffic;

        // Every test needs its own meshes, because their queries are not thread-safe.
        public Game(int seed)
        {
            var terrain = TerrainFitting.Fit(Track.Terrain, Canyon, Streets);
            var buildings = BuildingPlanner
                .Place(Streets, Track.Streets!.Blocks, terrain, TestData.BuildingSettings)
                .SelectMany(block => block)
                .ToArray();
            var start = new VehicleStart(TestData.CarSettings, Streets.GetStartPose(), Vector3.Zero);
            World = new GameWorld(
                [],
                [.. Enumerable.Repeat(start, 2 + TestData.TrafficSettings.CarCount)],
                [],
                [Streets.CreateCollision(), RoadProfile.CreateCollision(Canyon), BuildingCollision.Create(buildings)!],
                terrain);
            Opponent.Reset(Canyon.Samples[0].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
            Player.Reset(Course.Gates[0].Pose with
            {
                Position = Course.Gates[0].Pose.Position + Vector3.UnitY * Vehicle.RecoveryHeight
            }, Vector3.Zero);
            traffic = new CityTraffic(Map, World, firstVehicle: 2, TestData.TrafficSettings, seed);
            Race = new SprintRace(Map, World, Player, Opponent, Course, TestData.SprintSettings);
        }

        public GameWorld World { get; }

        public SprintRace Race { get; }

        public Vehicle Player => World.Vehicles[0];

        public Vehicle Opponent => World.Vehicles[1];

        public bool Step(VehicleInput input = default)
        {
            // The traffic is around the opponent, because the player does not drive in these tests.
            traffic.Step(Opponent.Body.Pose.Position);
            Player.Input = input;
            var hasWon = Race.Step();
            World.Step();

            return hasWon;
        }

        public void Start()
        {
            for (var i = 0; i < 30 * StepsPerSecond && !Race.TryStart(); i++)
            {
                Step();
            }

            Assert.That(Race.Current, Is.Not.Null);
        }

        public void Skip(SprintPhase phase, VehicleInput input = default)
        {
            for (var i = 0; i < 20 * StepsPerSecond && Race.Current!.Phase == phase; i++)
            {
                Step(input);
            }

            Assert.That(Race.Current!.Phase, Is.Not.EqualTo(phase));
        }

        /// <returns>True if the player has won.</returns>
        public bool JumpTo(int gate)
        {
            var pose = Course.Gates[gate].Pose;
            Player.Reset(pose with { Position = pose.Position + Vector3.UnitY * Vehicle.RecoveryHeight }, Vector3.Zero);

            return Race.Step();
        }

        /// <returns>The time in seconds.</returns>
        public float RunUntilFinished(float maxSeconds)
        {
            var i = 0;

            for (; i < maxSeconds * StepsPerSecond && Race.Current is not { Phase: SprintPhase.Finished }; i++)
            {
                Step();
            }

            Assert.That(
                Race.Current!.Phase,
                Is.EqualTo(SprintPhase.Finished),
                $"Gate {Race.Current.OpponentGate}, {Opponent.Body.Pose.Position}, {Opponent.ForwardSpeed} m/s");

            return (float)i / StepsPerSecond;
        }
    }
}
