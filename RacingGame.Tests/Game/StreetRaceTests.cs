using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Races through the shipped quarter.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class StreetRaceTests
{
    private const int StepsPerSecond = 240;

    private static readonly TrackData Track = RacingGame.Track.CreateCanyon().Files.Load();
    private static readonly Road Canyon = new(Track.Points);
    private static readonly StreetNetwork Streets = new(Track.Streets!);
    private static readonly RoadMap Map = new(Streets, Canyon);
    private static readonly StreetRaceEvent[] Events =
        [.. TestData.StreetRacePlans.Select(plan => StreetRaceEvent.Create(Map, plan))];

    private static IEnumerable<string> RacesWithOpponents =>
        TestData.StreetRacePlans.Where(plan => !plan.IsAlone).Select(plan => plan.Name);

    [Test]
    public void EveryZoneHasTwoRacesAndEveryKindIsThereThreeTimes()
    {
        foreach (var zone in Enum.GetValues<BlockStyle>())
        {
            Assert.That(Events.Count(offered => offered.Plan.Zone == zone), Is.GreaterThanOrEqualTo(2), $"{zone}");
        }

        foreach (var kind in Enum.GetValues<StreetRaceKind>())
        {
            Assert.That(Events.Count(offered => offered.Plan.Kind == kind), Is.GreaterThanOrEqualTo(3), $"{kind}");
        }
    }

    [Test]
    public void EveryRaceStartsInItsZoneAndAwayFromTheOthers()
    {
        foreach (var offered in Events)
        {
            TestContext.Out.WriteLine($"{offered.Plan.Name}: {offered.Course.Length:F0} m");
            Assert.That(offered.Course.Length, Is.InRange(900f, 7000f), offered.Plan.Name);

            var place = offered.Course.Gates[0].Place;
            var sample = Map.Ways[place.Way].GetSample(place.Sample);
            BlockStyle?[] zones =
                [Streets.GetBlockStyle(sample, isLeft: true), Streets.GetBlockStyle(sample, isLeft: false)];

            if (!offered.Plan.IsBossRace)
            {
                Assert.That(zones, Has.Some.EqualTo(offered.Plan.Zone), offered.Plan.Name);
            }

            foreach (var other in Events)
            {
                Assert.That(
                    other == offered || (other.Start - offered.Start).Length() > 60f,
                    $"{offered.Plan.Name}, {other.Plan.Name}");
            }
        }
    }

    [Test]
    public void NoRaceMakesADetourBetweenItsGates()
    {
        foreach (var offered in Events)
        {
            for (var i = 1; i < offered.Course.Gates.Length; i++)
            {
                var (from, to) = (offered.Course.Gates[i - 1], offered.Course.Gates[i]);
                var distance = Map.GetDistance(from.Place, to.Place);
                var straight = (to.Pose.Position - from.Pose.Position).Length();
                Assert.That(distance, Is.LessThan(3f * straight + 100f), $"{offered.Plan.Name}, gate {i}");
            }
        }
    }

    [Test]
    public void ACircuitRepeatsItsGates()
    {
        var circuit = GetEvent(StreetRaceKind.Circuit);
        var gates = circuit.Course.Gates;
        var single = new RaceCourse(Map, circuit.Plan.Points, lapCount: 1);

        Assert.That(gates.Length, Is.EqualTo(circuit.Plan.Laps * circuit.Plan.Points.Length + 1));
        Assert.That(gates[^1], Is.EqualTo(gates[0]));
        Assert.That(circuit.Course.Length, Is.EqualTo(circuit.Plan.Laps * single.Length).Within(1f));
    }

    [Test]
    public void AWrongPlanIsRejected()
    {
        var sprint = GetEvent(StreetRaceKind.Sprint).Plan;
        var drift = GetEvent(StreetRaceKind.Drift).Plan;

        Assert.That(() => (sprint with { Opponents = [] }).Validate(), Throws.ArgumentException);
        Assert.That(() => (sprint with { Opponents = [4] }).Validate(), Throws.ArgumentException);
        Assert.That(() => (sprint with { Laps = 2 }).Validate(), Throws.ArgumentException);
        Assert.That(() => (sprint with { Zone = null }).Validate(), Throws.ArgumentException);
        Assert.That(() => (sprint with { Unlocks = null }).Validate(), Throws.ArgumentException);
        Assert.That(() => (drift with { TargetScore = 0 }).Validate(), Throws.ArgumentException);
        Assert.That(() => (drift with { TimeLimit = 0f }).Validate(), Throws.ArgumentException);
    }

    [TestCaseSource(nameof(RacesWithOpponents))]
    public void SomebodyReachesTheFinishThroughTheTraffic(string name)
    {
        var game = new Game(seed: 1, Events.Single(offered => offered.Plan.Name == name));
        game.Start();
        var seconds = game.RunUntilFinished(maxSeconds: 420f);
        TestContext.Out.WriteLine(
            $"{seconds:F0} s, {game.Race.Course.Length / seconds * 3.6f:F0} km/h, gates " +
            string.Join(", ", Enumerable.Range(1, game.Race.RacerCount - 1).Select(game.Race.GetNextGate)));

        // The player has not moved.
        Assert.That(game.Race.HasWon, Is.False);
        Assert.That(game.Race.PlayerRank, Is.EqualTo(game.Race.RacerCount));
        Assert.That(game.Race.Course.Length / seconds, Is.GreaterThan(10f), "This is a race.");
    }

    /// <summary>A drift race needs a style that no simulated driver has.</summary>
    [TestCaseSource(nameof(RacesWithoutDrift))]
    public void AGoodDriverWinsWithGoodParts(string name)
    {
        const int stage = 2;
        var offered = Events.Single(offered => offered.Plan.Name == name);
        var car = TestData.TuningCatalog.Apply(
            TestData.CarSettings, [.. Enumerable.Repeat(stage, TuningCatalog.Parts.Length)]);
        var driving = TestData.StreetRaceSettings with
        {
            GripUse = 0.92f, GripUsePerLevel = 0f, MaxSpeedKmh = 300f, RubberBand = 0f
        };

        // Another traffic for another try. It stops a driver who cannot find a way around it.
        Assert.That(new[] { 1, 2, 3 }.Any(HasWon));

        bool HasWon(int seed)
        {
            var game = new Game(seed, offered);
            game.Player.ApplySettings(car);
            game.Start();
            game.Skip(StreetRacePhase.Countdown);
            var player = new StreetRacer(
                Map,
                game.World,
                game.Player,
                game.Player,
                game.Race,
                racer: 0,
                level: 1,
                driving,
                TestData.RivalSettings);

            while (game.Race.Phase != StreetRacePhase.Finished)
            {
                player.Step(takedowns: null);
                game.Step(game.Player.Input);
            }

            return game.Race.HasWon;
        }
    }

    [Test]
    public void AnOpponentWhoMissesAGateComesBack()
    {
        var game = new Game(seed: 1, Events[0]);
        game.Start();
        game.Skip(StreetRacePhase.Countdown);
        var gate = game.Race.Course.Gates[1].Place;
        game.Races.Opponents[0].Reset(
            Map.Ways[gate.Way].GetSample(gate.Sample + 20).GetPose(Vehicle.RecoveryHeight), Vector3.Zero);

        for (var i = 0; i < 30 * StepsPerSecond && game.Race.GetNextGate(1) == 1; i++)
        {
            game.Step();
        }

        Assert.That(game.Race.GetNextGate(1), Is.EqualTo(2));
    }

    [Test]
    public void AnOpponentWhoIsTakenDownLosesTimeAndComesBack()
    {
        var game = new Game(seed: 1, GetEvent(StreetRaceKind.Sprint));
        game.Start();
        game.Skip(StreetRacePhase.Countdown);

        for (var i = 0; i < 3 * StepsPerSecond; i++)
        {
            game.Step();
        }

        var before = Allocations.StartMeasuring();
        var opponent = game.Races.Opponents[0];
        var pose = opponent.Body.Pose;
        var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
        game.Player.Reset(
            pose with { Position = pose.Position + forward * -7f }, opponent.Body.LinearVelocity + forward * 35f);

        for (var i = 0; i < StepsPerSecond && game.Takedowns.Count == 0; i++)
        {
            game.Step();
        }

        var count = game.Takedowns.Count;
        var victim = game.Takedowns.Last.Victim;
        var damage = game.Races.GetDamage(0);
        game.Player.Reset(pose with { Position = pose.Position + forward * -40f }, Vector3.Zero);
        var steps = 0;

        for (; steps < 20 * StepsPerSecond && game.Races.GetDamage(0) >= 1f; steps++)
        {
            game.Step();
        }

        for (var i = 0; i < 3 * StepsPerSecond; i++)
        {
            game.Step();
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(count, Is.EqualTo(1));
        Assert.That(victim, Is.SameAs(opponent));
        Assert.That(damage, Is.EqualTo(1f));
        Assert.That(
            steps / (float)StepsPerSecond, Is.EqualTo(TestData.RivalSettings.RaceWreckTime).Within(0.1f));
        Assert.That(opponent.ForwardSpeed, Is.GreaterThan(5f));
        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void ThePlayerWinsByPassingAllGatesFirst(
        [Values(StreetRaceKind.Sprint, StreetRaceKind.Circuit, StreetRaceKind.Checkpoint)] StreetRaceKind kind)
    {
        var game = new Game(seed: 1, GetEvent(kind));
        game.Start();
        game.Skip(StreetRacePhase.Countdown);
        var race = game.Race;
        Assert.That(game.JumpTo(gate: 2), Is.False);
        Assert.That(race.PlayerGate, Is.EqualTo(1), "Skipping a gate does not count.");
        Assert.That(race.PlayerLap, Is.EqualTo(1));

        for (var i = 1; i < race.Course.Gates.Length - 1; i++)
        {
            Assert.That(game.JumpTo(i), Is.False);
            Assert.That(race.PlayerGate, Is.EqualTo(i + 1));
        }

        Assert.That(race.PlayerRank, Is.EqualTo(1));
        Assert.That(race.PlayerLap, Is.EqualTo(game.Races.CurrentEvent!.Plan.Laps));
        Assert.That(game.JumpTo(race.Course.Gates.Length - 1), Is.True);
        Assert.That(race.HasWon);
        Assert.That(game.Races.Step(), Is.False, "A win only counts once.");
    }

    [Test]
    public void TheClockEndsACheckpointRaceAndGatesGiveMoreTime()
    {
        var offered = GetEvent(StreetRaceKind.Checkpoint);
        var game = new Game(seed: 1, offered);
        game.Start();
        game.Skip(StreetRacePhase.Countdown);
        var before = game.Race.TimeLeft;
        game.JumpTo(gate: 1);
        Assert.That(game.Race.TimeLeft - before, Is.EqualTo(offered.Plan.GateTime).Within(0.1f));

        var seconds = game.RunUntilFinished(maxSeconds: 100f);
        Assert.That(seconds, Is.EqualTo(offered.Plan.TimeLimit + offered.Plan.GateTime).Within(0.5f));
        Assert.That(game.Race.IsOutOfTime);
        Assert.That(game.Race.HasWon, Is.False);
    }

    [Test]
    public void ADriftNeedsEnoughPoints([Values] bool hasEnough)
    {
        var offered = GetEvent(StreetRaceKind.Drift);
        offered = offered with { Plan = offered.Plan with { TargetScore = 100 } };
        var game = new Game(seed: 1, offered);
        game.Start();
        game.Skip(StreetRacePhase.Countdown);

        for (var i = 0; hasEnough && i < StepsPerSecond; i++)
        {
            game.Race.Drift!.Step(slideAngle: 0.7f, speed: 25f, hasContact: false);
        }

        for (var i = 1; i < game.Race.Course.Gates.Length; i++)
        {
            Assert.That(
                game.JumpTo(i),
                Is.EqualTo(hasEnough && i == game.Race.Course.Gates.Length - 1),
                "The finish decides, and it also counts the last series.");
        }

        Assert.That(game.Race.HasWon, Is.EqualTo(hasEnough));
    }

    [Test]
    public void ALongerSeriesCountsMoreAndATouchLosesIt()
    {
        var settings = TestData.StreetRaceSettings;
        var drift = new DriftScore(settings);
        Slide(settings.DriftMultiplierTime + 0.5f);
        Assert.That(drift.Multiplier, Is.EqualTo(2));
        Assert.That(drift.Total, Is.Zero, "The series is not over.");

        // A short pause does not end it, a long one does.
        Straighten(settings.DriftPauseTime / 2f);
        Slide(seconds: 0.5f);
        var series = drift.Series;
        Assert.That(series, Is.GreaterThan(1000f));
        Straighten(settings.DriftPauseTime * 1.1f);
        Assert.That(drift.Total, Is.EqualTo(series).Within(0.1f));
        Assert.That(drift.HasSeries, Is.False);

        Slide(seconds: 1f);
        Assert.That(drift.Step(slideAngle: 0.7f, speed: 25f, hasContact: true), Is.True);
        Assert.That(drift.Series, Is.Zero);
        Assert.That(drift.Total, Is.EqualTo(series).Within(0.1f), "Older points stay.");

        // Neither a spin nor a slow slide is a drift.
        drift.Step(slideAngle: 2.5f, speed: 25f, hasContact: false);
        drift.Step(slideAngle: 0.7f, speed: 5f, hasContact: false);
        Assert.That(drift.HasSeries, Is.False);

        void Slide(float seconds) => Repeat(seconds, angle: -0.7f);
        void Straighten(float seconds) => Repeat(seconds, angle: 0f);

        void Repeat(float seconds, float angle)
        {
            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                drift.Step(angle, speed: 25f, hasContact: false);
            }
        }
    }

    [Test]
    public void NobodyDrivesDuringTheCountdown()
    {
        var game = new Game(seed: 1, GetFullEvent());
        game.Start();
        WorldPosition[] before = [game.Player.Body.Pose.Position, .. GetOpponentPositions(game)];
        game.Skip(StreetRacePhase.Countdown, new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f));
        WorldPosition[] after = [game.Player.Body.Pose.Position, .. GetOpponentPositions(game)];

        for (var i = 0; i < before.Length; i++)
        {
            Assert.That((after[i] - before[i]).Length(), Is.LessThan(1f));

            for (var j = 0; j < i; j++)
            {
                Assert.That((after[i] - after[j]).Length(), Is.GreaterThan(3f), "Everybody has their own place.");
            }
        }
    }

    [Test]
    public void TheIntroShowsEveryCarAndEndsBehindThePlayer([Values] bool isAlone)
    {
        var game = new Game(seed: 1, isAlone ? GetEvent(StreetRaceKind.Drift) : GetFullEvent());
        game.Start(hasIntro: true);
        var chaseCamera = new ChaseCamera(TestData.CameraSettings);
        var wasSmoking = new bool[game.Race.RacerCount];
        var closest = Enumerable.Repeat(float.PositiveInfinity, game.Race.RacerCount).ToArray();
        var last = default(WorldPosition);
        var steps = 0;

        for (; game.Race.Phase == StreetRacePhase.Intro; steps++)
        {
            var camera = GetCamera();
            var movement = (camera.Position - last).Length();
            Assert.That(steps == 0 || movement < 25f / StepsPerSecond, $"{movement * StepsPerSecond} m/s");
            last = camera.Position;

            for (var i = 0; i < closest.Length; i++)
            {
                var car = i == 0 ? game.Player : game.Races.Opponents[i - 1];
                var pose = car.Body.Pose;
                var local = Vector3.Transform(
                    camera.Position - pose.Position, Quaternion.Conjugate(pose.Orientation));
                var outside = Vector3.Max(Vector3.Abs(local) - car.Settings.BodySize / 2f, Vector3.Zero).Length();
                Assert.That(outside, Is.GreaterThan(0.3f), $"The camera is in car {i} after {steps} steps.");
                closest[i] = MathF.Min(closest[i], outside);
                wasSmoking[i] |= car.TryGetTireContact(3, out var contact) && contact.SlipSpeed > 10f;
            }

            game.Step();
        }

        Assert.That((float)steps / StepsPerSecond, Is.EqualTo(game.Race.IntroTime).Within(0.1f));
        Assert.That((last - chaseCamera.Pose.Position).Length(), Is.LessThan(0.1f));
        Assert.That(closest, Has.All.LessThan(2.5f));
        Assert.That(wasSmoking, Has.All.True);

        Pose GetCamera()
        {
            chaseCamera.Update(
                game.World,
                game.Player.Body.Pose,
                Vector3.Zero,
                isBoosting: false,
                lookInput: Vector2.Zero,
                deltaTime: 1f / StepsPerSecond);

            return RaceIntroCamera.Get(
                game.Races, game.Player, interpolationAmount: 1f, chaseCamera.Pose, chaseCamera.FieldOfView).Pose;
        }
    }

    [Test]
    public void ARaceOnlyStartsAtItsStart()
    {
        var game = new Game(seed: 1, Events[0]);
        game.Player.Reset(Streets.GetStartPose(), Vector3.Zero);

        Assert.That(game.Races.OfferedEvent, Is.Null);
        Assert.That(game.Races.TryStart(), Is.False);
        Assert.That(game.Races.Opponents.ToArray().Any(opponent => opponent.IsActive), Is.False);
    }

    [Test]
    public void ARunningRaceStartsAgain()
    {
        var offered = GetEvent(StreetRaceKind.Sprint);
        var game = new Game(seed: 1, offered);
        Assert.That(game.Races.CanRestart, Is.False);
        game.Start();
        game.Skip(StreetRacePhase.Countdown, new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f));

        for (var i = 0; i < 1200; i++)
        {
            game.Step(new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f));
        }

        game.Races.Restart();

        Assert.That(game.Race.Phase, Is.EqualTo(StreetRacePhase.Countdown));
        Assert.That(game.Race.PlayerGate, Is.EqualTo(1));
        Assert.That((game.Player.Body.Pose.Position - offered.Start).Length(), Is.LessThan(10f));
        Assert.That((game.Races.Opponents[0].Body.Pose.Position - offered.Start).Length(), Is.LessThan(10f));
    }

    [Test]
    public void TheOpponentsLeaveOutOfSightAfterTheRace()
    {
        var game = new Game(seed: 1, GetFullEvent());
        game.Start();
        game.Skip(StreetRacePhase.Countdown);
        game.Race.Lose();

        for (var i = 0; i < 240 * StepsPerSecond && game.Races.Opponents.ToArray().Any(car => car.IsActive); i++)
        {
            game.Step();
        }

        foreach (var opponent in game.Races.Opponents)
        {
            Assert.That(opponent.IsActive, Is.False);
            Assert.That(
                Visibility.CanSee(game.World, game.Player.Body.Pose.Position, opponent.Body.Pose.Position), Is.False);
        }

        Assert.That(game.Races.Current, Is.Null);
    }

    [Test]
    public void ARaceDoesNotAllocate([Values] bool isInIntro)
    {
        var game = new Game(seed: 1, GetFullEvent());
        game.Start(hasIntro: isInIntro);

        if (isInIntro)
        {
            StepAndShow();
            var before = Allocations.StartMeasuring();
            StepAndShow();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
            return;
        }

        game.Skip(StreetRacePhase.Countdown);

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

        void StepAndShow()
        {
            game.Step();
            RaceIntroCamera.Get(
                game.Races, game.Player, interpolationAmount: 1f, game.Player.Body.Pose, endFieldOfView: 1f);
        }
    }

    private static IEnumerable<string> RacesWithoutDrift() => Events
        .Where(offered => offered.Plan.Kind != StreetRaceKind.Drift)
        .Select(offered => offered.Plan.Name);

    private static StreetRaceEvent GetEvent(StreetRaceKind kind) =>
        Events.First(offered => offered.Plan.Kind == kind);

    private static StreetRaceEvent GetFullEvent() =>
        Events.First(offered => offered.Plan.Opponents.Length == StreetRaces.MaxOpponentCount);

    private static WorldPosition[] GetOpponentPositions(Game game) =>
        [.. game.Races.Opponents.ToArray().Select(opponent => opponent.Body.Pose.Position)];

    private sealed class Game
    {
        private const int FirstTrafficCar = 1 + StreetRaces.MaxOpponentCount;

        private readonly CityTraffic traffic;
        private readonly StreetRaceEvent offered;

        // Every test needs its own meshes, because their queries are not thread-safe.
        public Game(int seed, StreetRaceEvent offered)
        {
            this.offered = offered;
            var terrain = TerrainFitting.Fit(Track.Terrain, Canyon, Streets);
            var buildings = BuildingPlanner
                .Place(Streets, Track.Streets!.Blocks, terrain, TestData.BuildingSettings)
                .SelectMany(block => block)
                .ToArray();
            var start = new VehicleStart(TestData.CarSettings, Streets.GetStartPose(), Vector3.Zero);
            World = new GameWorld(
                [],
                [
                    .. Enumerable.Repeat(start, FirstTrafficCar + TestData.TrafficSettings.CarCount),
                    start with { Settings = TestData.MaraCar }
                ],
                [],
                [Streets.CreateCollision(), RoadProfile.CreateCollision(Canyon), BuildingCollision.Create(buildings)!],
                terrain);
            Takedowns = new Takedowns(World, Player, FirstTrafficCar, TestData.TrafficSettings.CarCount);
            Races = new StreetRaces(
                Map,
                World,
                Player,
                World.Vehicles[1..FirstTrafficCar],
                [offered],
                TestData.StreetRaceSettings,
                TestData.RivalSettings,
                boss: World.Vehicles[^1])
            {
                Takedowns = Takedowns,
                OffersBossRace = true
            };
            World.Vehicles[^1].Deactivate();
            JumpTo(offered.Course.Gates[0]);
            traffic = new CityTraffic(Map, World, FirstTrafficCar, TestData.TrafficSettings, seed);
        }

        public GameWorld World { get; }

        public Takedowns Takedowns { get; }

        public StreetRaces Races { get; }

        public StreetRace Race => Races.Current!;

        public Vehicle Player => World.Vehicles[0];

        public void Step(VehicleInput input = default)
        {
            // The traffic is around an opponent, because the player does not drive in these tests.
            var center = Races.Opponents[0].IsActive ? Races.Opponents[0] : Player;
            traffic.Step(center.Body.Pose.Position);
            Player.Input = input;
            Races.Step();
            World.Step();
            Takedowns.Step();
        }

        public void Start(bool hasIntro = false)
        {
            for (var i = 0; i < 30 * StepsPerSecond && !Races.TryStart(); i++)
            {
                Step();
            }

            Assert.That(Races.Current, Is.Not.Null, offered.Plan.Name);

            if (!hasIntro)
            {
                Race.SkipIntro();
            }
        }

        public void Skip(StreetRacePhase phase, VehicleInput input = default)
        {
            for (var i = 0; i < 20 * StepsPerSecond && Race.Phase == phase; i++)
            {
                Step(input);
            }

            Assert.That(Race.Phase, Is.Not.EqualTo(phase));
        }

        /// <returns>True if the player has won.</returns>
        public bool JumpTo(int gate)
        {
            JumpTo(offered.Course.Gates[gate]);

            return Races.Step();
        }

        /// <returns>The time in seconds.</returns>
        public float RunUntilFinished(float maxSeconds)
        {
            var i = 0;

            for (; i < maxSeconds * StepsPerSecond && Race.Phase != StreetRacePhase.Finished; i++)
            {
                Step();
            }

            Assert.That(
                Race.Phase,
                Is.EqualTo(StreetRacePhase.Finished),
                () => string.Join(
                    "; ",
                    Races.Opponents.ToArray().Select(car =>
                        $"{car.IsActive} {car.Body.Pose.Position} {car.ForwardSpeed:F0} m/s")));

            return (float)i / StepsPerSecond;
        }

        private void JumpTo(in RaceGate gate) => Player.Reset(
            gate.Pose with { Position = gate.Pose.Position + Vector3.UnitY * Vehicle.RecoveryHeight }, Vector3.Zero);
    }
}
