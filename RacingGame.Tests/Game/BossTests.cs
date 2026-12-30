using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Navigation;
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
    private static readonly StreetNetwork Streets = new(Track.Streets!);
    private static readonly HeightField Terrain = TerrainFitting.Fit(Track.Terrain, Canyon, Streets);
    private static readonly RoadMap Map = new(Streets, Canyon);
    private static readonly StreetRaceEvent CityRace =
        StreetRaceEvent.Create(Map, TestData.StreetRacePlans.Single(plan => plan.IsBossRace));

    [Test]
    public void SheOnlyAcceptsEnoughZones()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones - 1);
        Assert.That((game.Boss.Position - CityRace.Start).Length(), Is.LessThan(15f), "She is still in the city.");
        game.JumpTo(CityRace.Course.Gates[0]);
        Assert.That(game.Boss.IsPlayerClose);
        Assert.That(game.Boss.TryContinue(), Is.False);
        Assert.That(game.Race.Duel, Is.Null);

        game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        Assert.That(game.Boss.TryContinue(), Is.False, "The player is still at the top.");
        game.DriveToMara();
        Assert.That(game.Boss.IsPlayerClose);
        game.StartDuel();
        Assert.That(game.Race.Duel, Is.Not.Null);
        Assert.That(
            (game.Player.Body.Pose.Position - Canyon.Samples[0].Center).Length(),
            Is.LessThan(50f),
            "The duel starts at the top.");
    }

    [Test]
    public void SheWaitsUntilSomebodyChallengesHer()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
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
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.DriveToMara();
        game.StartDuel();
        game.Run(TestData.DuelSettings.CountdownTime + 1f);
        Assert.That(game.Career.HasBeatenMara, Is.False);

        // She falls off the road.
        var below = game.Mara.Body.Pose.Position + Vector3.UnitY * -60f;
        game.Mara.Reset(new Pose(below, Quaternion.Identity), Vector3.Zero);
        game.Run(seconds: 0.1f);
        Assert.That(game.Race.Duel, Is.Not.Null);
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Finished));
        Assert.That(game.Career.HasBeatenMara);
    }

    [Test]
    public void ALostDuelChangesNothingAndCanBeRepeatedAtOnce()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.DriveToMara();
        game.StartDuel();

        // The player does not drive.
        game.Run(seconds: 60f);
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Finished));
        Assert.That(game.Career.HasBeatenMara, Is.False);

        Assert.That(game.Boss.TryContinue());
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Countdown));
    }

    [Test]
    public void SheReturnsWhenThePlayerGivesUp()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.DriveToMara();
        game.StartDuel();
        game.Run(TestData.DuelSettings.CountdownTime + 3f);
        game.Boss.TryContinue();

        Assert.That(game.Race.Duel, Is.Null);
        Assert.That((game.Mara.Body.Pose.Position - game.Boss.Position).Length(), Is.LessThan(1f));
    }

    [Test]
    public void ADuelCanStartAgainAndEndAtAnyTime()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.DriveToMara();
        game.StartDuel();
        game.Run(TestData.DuelSettings.CountdownTime + 3f);

        game.Race.Restart();
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Countdown));
        Assert.That((game.Player.Body.Pose.Position - Canyon.Samples[0].Center).Length(), Is.LessThan(50f));

        game.Boss.GiveUp();
        Assert.That(game.Race.Duel, Is.Null);
        Assert.That((game.Mara.Body.Pose.Position - game.Boss.Position).Length(), Is.LessThan(1f));
        Assert.That(game.Career.HasBeatenMara, Is.False);
    }

    [Test]
    public void TheRaceInTheCityComesFirst()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones, hasWonCityRace: false);
        game.Step();
        Assert.That((game.Boss.Position - CityRace.Start).Length(), Is.LessThan(15f), "She waits at its start.");
        Assert.That((game.Mara.Body.Pose.Position - game.Boss.Position).Length(), Is.LessThan(1f));

        game.JumpTo(CityRace.Course.Gates[0]);
        Assert.That(game.Boss.IsPlayerClose);
        Assert.That(game.Boss.TryContinue(), Is.False);
        Assert.That(game.Races.TryStart());
        Assert.That(game.Boss.IsWaiting, Is.False);
        Assert.That(game.Races.Opponents.ToArray(), Does.Contain(game.Mara));
        game.Races.Current!.SkipIntro();
        game.Run(TestData.StreetRaceSettings.CountdownTime + 3f);
        Assert.That(game.Mara.ForwardSpeed, Is.GreaterThan(10f), "She drives.");

        for (var i = 1; i < CityRace.Course.Gates.Length; i++)
        {
            game.JumpTo(CityRace.Course.Gates[i]);
            game.Step();
        }

        Assert.That(game.Career.IsDuelUnlocked);
        Assert.That(game.Career.HasBeatenMara, Is.False);

        // She drives away until nobody sees her, and then waits in the canyon.
        for (var i = 0; i < 240 && !game.Boss.IsWaiting; i++)
        {
            game.Run(seconds: 1f);
        }

        game.Step();
        Assert.That(game.Boss.IsWaiting);
        Assert.That(game.Races.OffersBossRace, Is.False);
        Assert.That((game.Mara.Body.Pose.Position - Canyon.Samples[^1].Center).Length(), Is.LessThan(60f));
    }

    [Test]
    public void HerRaceIsOnlyOfferedWithEnoughZones()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones - 1, hasWonCityRace: false);
        game.JumpTo(CityRace.Course.Gates[0]);
        game.Step();

        Assert.That(game.Boss.IsPlayerClose);
        Assert.That(game.Races.OfferedEvent, Is.Null);
    }

    [Test]
    public void SheStopsAcrossTheRoadInFrontOfThePlayer()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.DriveToMara();
        Assert.That(game.Boss.TryContinue());
        var entrance = game.Boss.Entrance!;
        var steps = 0;
        var fastest = 0f;
        var smokeSteps = 0;
        var cutCount = 0;
        var last = default(WorldPosition);

        while (game.Boss.Entrance != null)
        {
            var camera = BossEntranceCamera.Get(entrance, game.Player, game.Mara, interpolationAmount: 1f).Pose;
            cutCount += steps > 0 && (camera.Position - last).Length() > 45f / StepsPerSecond ? 1 : 0;
            last = camera.Position;
            AssertIsOutside(camera.Position, game.Player, steps);
            AssertIsOutside(camera.Position, game.Mara, steps);

            Assert.That(game.Step(), Is.EqualTo(game.Boss.Entrance == null), "The duel begins at the top.");
            fastest = MathF.Max(fastest, game.Mara.ForwardSpeed);
            smokeSteps += game.Mara.TryGetTireContact(3, out var contact) && contact.SlipSpeed > 10f ? 1 : 0;

            if (++steps == (int)((BossEntrance.StopTime + 0.5f) * StepsPerSecond))
            {
                var distance = (game.Mara.Body.Pose.Position - game.Player.Body.Pose.Position).Length();
                var forward = Vector3.Transform(-Vector3.UnitZ, game.Mara.Body.Pose.Orientation);
                var own = Vector3.Transform(-Vector3.UnitZ, game.Player.Body.Pose.Orientation);
                Assert.That(distance, Is.InRange(5.5f, 7f));
                Assert.That(MathF.Abs(Vector3.Dot(forward, own)), Is.LessThan(0.3f));
                Assert.That(game.Mara.Body.LinearVelocity.Length(), Is.LessThan(0.5f));
            }
        }

        Assert.That((float)steps / StepsPerSecond, Is.EqualTo(BossEntrance.Duration).Within(0.1f));
        Assert.That(cutCount, Is.EqualTo(1));
        Assert.That(fastest, Is.GreaterThan(20f));
        Assert.That(smokeSteps, Is.GreaterThan(1.5f * StepsPerSecond));
        Assert.That(game.Race.Duel!.Phase, Is.EqualTo(DuelPhase.Countdown));
        Assert.That((game.Player.Body.Pose.Position - Canyon.Samples[0].Center).Length(), Is.LessThan(50f));

        // Only the first time.
        game.Boss.GiveUp();
        game.DriveToMara();
        Assert.That(game.Boss.TryContinue());
        Assert.That(game.Boss.Entrance, Is.Null);
        Assert.That(game.Race.Duel, Is.Not.Null);

        static void AssertIsOutside(WorldPosition camera, Vehicle car, int step)
        {
            var pose = car.Body.Pose;
            var local = Vector3.Transform(camera - pose.Position, Quaternion.Conjugate(pose.Orientation));
            var outside = Vector3.Max(Vector3.Abs(local) - car.Settings.BodySize / 2f, Vector3.Zero).Length();
            Assert.That(outside, Is.GreaterThan(0.3f), $"The camera is in a car after {step} steps.");
        }
    }

    [Test]
    public void TheEntranceDoesNotAllocate()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.DriveToMara();
        game.Boss.TryContinue();
        Show(steps: 10);
        var before = Allocations.StartMeasuring();
        Show(steps: 5 * StepsPerSecond);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);

        void Show(int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                game.Step();
                BossEntranceCamera.Get(game.Boss.Entrance!, game.Player, game.Mara, interpolationAmount: 0.5f);
            }
        }
    }

    [Test]
    public void SheIsFasterThanTheOldOpponentAndStaysOnTheRoad()
    {
        var old = DriveDown(TestData.DriverSettings, TestData.CarSettings);
        var mara = DriveDown(TestData.MaraSettings, TestData.MaraCar);
        TestContext.Out.WriteLine($"old {old:F1} s, Mara {mara:F1} s");

        Assert.That(mara, Is.LessThan(old - 2f));
    }

    [Test]
    public void SheStaysOnTheRoadUnderPressure()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.Player.ApplySettings(TestData.MaraCar);
        game.DriveToMara();
        game.StartDuel();
        var settings = TestData.DriverSettings with { GripUse = 0.94f };
        var driver = new Driver(game.Player, new RacingLine(Canyon, TestData.MaraCar, settings));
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

    [Test]
    public void TheStockCarHasNoChance()
    {
        var game = new Game(TestData.ProgressSettings.MaraUnlockZones);
        game.DriveToMara();
        game.StartDuel();
        var driver = new Driver(
            game.Player, new RacingLine(Canyon, TestData.CarSettings, TestData.DriverSettings));

        for (var i = 0; i < 200 * StepsPerSecond && game.Race.Duel!.Phase != DuelPhase.Finished; i++)
        {
            driver.Update(DriverOrder.FollowLine);
            game.Run(1f / StepsPerSecond);
        }

        Assert.That(game.Race.Duel!.Decision, Is.EqualTo(DuelDecision.LeftBehind));
        Assert.That(game.Race.Duel.HasWon, Is.False);
    }

    /// <returns>The time in seconds from the start to the finish.</returns>
    private static float DriveDown(DriverSettings settings, VehicleSettings car)
    {
        // Nobody helps or disturbs her.
        var game = new Game(
            TestData.ProgressSettings.MaraUnlockZones, settings with { RubberBand = 0f, Aggression = 0f });
        game.Mara.ApplySettings(car);
        game.Mara.Reset(Canyon.Samples[35].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        var line = new RacingLine(Canyon, car, settings);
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
        public Game(int zones, DriverSettings? settings = null, bool hasWonCityRace = true)
        {
            var top = new VehicleStart(
                TestData.CarSettings, Canyon.Samples[10].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
            World = new GameWorld(
                [],
                [
                    top,
                    top with { Settings = TestData.MaraCar },
                    .. Enumerable.Repeat(top, StreetRaces.MaxOpponentCount)
                ],
                [],
                [RoadProfile.CreateCollision(Canyon), Streets.CreateCollision()],
                Terrain,
                BreakableRails.CreateParts(Canyon),
                TestData.BarrierSettings);
            Race = new Race(
                Canyon, World, Player, Mara, settings ?? TestData.MaraSettings, TestData.DuelSettings);
            Career = new Career(
                TestData.ProgressSettings,
                TestData.StreetRacePlans,
                wonRaces: TestData.StreetRacePlans
                    .Where(race => race.IsBossRace ? hasWonCityRace : (int?)race.Zone < zones)
                    .Select(race => race.Name));
            Races = new StreetRaces(
                Map,
                World,
                Player,
                World.Vehicles.Slice(2, StreetRaces.MaxOpponentCount),
                [CityRace],
                TestData.StreetRaceSettings,
                TestData.RivalSettings,
                Mara);
            Boss = new Boss(Canyon, Race, Races, Map, Player, Mara, Career);
        }

        public GameWorld World { get; }

        public Race Race { get; }

        public StreetRaces Races { get; }

        public Career Career { get; }

        public Boss Boss { get; }

        public Vehicle Player => World.Vehicles[0];

        public Vehicle Mara => World.Vehicles[1];

        public void JumpTo(in RaceGate gate) => Player.Reset(
            gate.Pose with { Position = gate.Pose.Position + Vector3.UnitY * Vehicle.RecoveryHeight }, Vector3.Zero);

        public void DriveToMara()
        {
            var pose = Canyon.Samples[Canyon.FindClosestSample(Boss.Position) - 8].GetPose(Vehicle.RecoveryHeight);
            Player.Reset(pose, Vector3.Zero);
        }

        /// <summary>Challenges her and skips her entrance.</summary>
        public void StartDuel()
        {
            Assert.That(Boss.TryContinue());
            Assert.That(Boss.TryContinue());
        }

        /// <returns>True if the player was moved.</returns>
        public bool Step()
        {
            var wasMoved = Boss.Step();

            if (Races.Step())
            {
                Career.WinRace(CityRace.Plan);
            }

            World.Step();

            return wasMoved;
        }

        public void Run(float seconds)
        {
            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                Step();
            }
        }
    }
}
