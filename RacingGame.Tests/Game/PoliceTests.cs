using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Lets the police of the shipped quarter hunt.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class PoliceTests
{
    private const int StepsPerSecond = 240;

    // The last heat level starts before the first road block, so all of them can have nails.
    private const float HeatTimeForNails = 0.01f;

    private static readonly TrackData Track = RacingGame.Track.CreateCanyon().Files.Load();
    private static readonly Road Canyon = new(Track.Points);
    private static readonly StreetNetwork Streets = new(Track.Streets!);
    private static readonly RoadMap Map = new(Streets, Canyon);
    private static readonly HeightField Terrain = TerrainFitting.Fit(Track.Terrain, Canyon, Streets);
    private static readonly Building[] Buildings =
    [
        .. BuildingPlanner.Place(Streets, Track.Streets!.Blocks, Terrain, TestData.BuildingSettings)
            .SelectMany(block => block)
    ];

    [Test]
    public void AnOffenderWhoStopsIsCaught([Values(1, 2, 3, 4)] int seed)
    {
        var game = new Chase(seed);
        game.StartPursuit();
        game.Night.Career.AddWreck();

        // Flees for a while and gives up then.
        var result = game.Run(seconds: 120f, time => time < 15f ? 25f : 0f);

        Assert.That(result, Is.EqualTo(PursuitEvent.Caught));
        Assert.That(game.Night.Career.Respect.Tonight, Is.Zero);
    }

    [Test]
    public void APatrolIgnoresAPlayerWhoObeysTheRules()
    {
        var game = new Chase(seed: 1);

        Assert.That(game.Run(seconds: 120f, _ => 13f), Is.EqualTo(PursuitEvent.None));
        Assert.That(game.Patrol.IsActive);
    }

    [Test]
    public void WhoLosesThePoliceEscapes()
    {
        var game = new Chase(seed: 1);
        game.StartPursuit();
        game.HidePlayer();

        Assert.That(game.Run(seconds: 120f, _ => 0f), Is.EqualTo(PursuitEvent.Escaped));
        Assert.That(game.Police.HasNewResult);
        Assert.That(game.CountHunters(), Is.Zero);
        Assert.That(
            game.Night.Career.Respect.Tonight,
            Is.GreaterThanOrEqualTo(TestData.ProgressSettings.EscapePerHeatLevel * game.Police.Heat.Level));
    }

    [Test]
    public void RespectOnlyGetsSavedInTheHideoutWithoutPursuers()
    {
        var game = new Chase(seed: 1);
        game.Night.Career.AddWreck();
        game.StartPursuit();
        var tonight = game.Night.Career.Respect.Tonight;
        game.EnterHideout();
        Assert.That(game.Night.Hideout.IsOccupied, Is.False);
        Assert.That(game.Night.Career.Respect.Saved, Is.Zero);

        game.Police.Step(isOnDuty: false);
        game.EnterHideout();
        Assert.That(game.Night.Hideout.IsOccupied);
        Assert.That(game.Night.Career.Respect.Saved, Is.GreaterThanOrEqualTo(tonight));
        Assert.That(game.Night.Career.Respect.Tonight, Is.Zero);
    }

    [Test]
    public void ThePoliceTurnsAroundEvenIfItCannotReverse()
    {
        var samples = TestData.GetStreet(Streets, "Teehausgasse").Samples;
        var place = samples[75].GetPose(Vehicle.RecoveryHeight);
        var wall = new StaticBox(
            place with { Position = place.Position + samples[75].Forward * -3f }, new Vector3(1.5f, 1f, 0.3f));
        var game = new Chase(seed: 1, wall);
        game.StartPursuit();
        game.PlacePlayer(samples[10], isBackwards: true);
        game.PlacePolice(samples[75], isBackwards: false);

        Assert.That(game.Run(seconds: 40f, _ => 0f), Is.EqualTo(PursuitEvent.Caught));
    }

    [Test]
    public void APursuitContinuesInTheCanyon()
    {
        var game = new Chase(seed: 1);
        game.StartPursuit();

        // The canyon ends in the city. The police is behind the player.
        var end = Canyon.Samples.Length - 1;
        game.PlacePlayer(Canyon.Samples[end - 150], isBackwards: true);
        game.PlacePolice(Canyon.Samples[end - 120], isBackwards: true);

        Assert.That(
            game.Run(seconds: 60f, time => time < 20f ? 22f : 0f),
            Is.EqualTo(PursuitEvent.Caught));
        Assert.That(Canyon.Samples[Canyon.FindClosestSample(game.PlayerPosition)]
            .IsOnSurface(game.PlayerPosition));
    }

    [Test]
    public void AfterARamThatThePatrolSeesItHunts()
    {
        var game = new Chase(seed: 1);

        // Drives slowly into the patrol itself.
        Assert.That(game.RamPolice(), Is.EqualTo(PursuitEvent.Started));
    }

    [Test]
    public void APlayerWhoIsHitWhileStandingIsNotHunted()
    {
        var game = new Chase(seed: 1);
        game.LetPoliceHitPlayer(speed: 12f);

        Assert.That(game.Police.Pursuit.State, Is.EqualTo(PursuitState.None));
    }

    [Test]
    public void OffDutyThePoliceGivesUp()
    {
        var game = new Chase(seed: 1);
        game.StartPursuit();
        game.Police.Step(isOnDuty: false);

        Assert.That(game.Police.Pursuit.State, Is.EqualTo(PursuitState.None));
    }

    [Test]
    public void MoreCarsJoinWithTheHeatAndLeaveAfterwards()
    {
        var game = new Chase(seed: 2);
        game.StartPursuit();
        var most = 0;

        for (var i = 0; i < 150 * StepsPerSecond && game.Police.Pursuit.State != PursuitState.None; i++)
        {
            game.Step(maxSpeed: 30f);
            var count = game.CountHunters();
            most = Math.Max(most, count);
            Assert.That(count, Is.LessThanOrEqualTo(game.Police.Heat.CarCount));
        }

        TestContext.Out.WriteLine($"Heat {game.Police.Heat.Level}, {most} cars");
        Assert.That(most, Is.GreaterThan(1));

        // The player stops, so the pursuit ends, and the cars leave as soon as they are out of sight.
        game.Run(seconds: 60f, _ => 0f);
        Assert.That(game.Police.Pursuit.State, Is.EqualTo(PursuitState.None));

        // After the crash, cars can lie on each other. A player would also ask for a new start.
        game.PutPlayerOnStreet();

        for (var i = 0; i < 120 * StepsPerSecond && game.CountActive() > 1; i++)
        {
            game.Step(maxSpeed: 15f);
        }

        Assert.That(game.CountActive(), Is.LessThanOrEqualTo(1));
    }

    [Test]
    public void ThePoliceRamsFromTheSecondHeatLevel()
    {
        // A pursuer can still bump into a player who brakes hard.
        Assert.That(CountRams(heatTime: 10_000f), Is.LessThanOrEqualTo(3));

        // On average, there are twice as many. A few runs of this length would differ too much from each other.
        Assert.That(CountRams(heatTime: 1f), Is.GreaterThanOrEqualTo(7));

        static int CountRams(float heatTime)
        {
            var count = 0;

            for (var seed = 1; seed <= 8; seed++)
            {
                var game = new Chase(seed, heatTime, []);
                game.StartPursuit();
                var rams = game.CountRams(seconds: 40f, speed: 18f);
                TestContext.Out.WriteLine($"Heat {game.Police.Heat.Level}, seed {seed}: {rams} rams");
                count += rams;
            }

            return count;
        }
    }

    [Test]
    public void HardCrashesWreckAPatrolCar()
    {
        var game = new Chase(seed: 1);
        game.StartPursuit();
        var heat = game.Police.Heat.Progress;
        var car = game.PatrolCar;
        var crashes = 0;

        while (!car.IsWrecked && crashes < 10)
        {
            game.CrashIntoPolice(speed: 25f);
            crashes++;
        }

        TestContext.Out.WriteLine($"Wrecked after {crashes} crashes");
        Assert.That(crashes, Is.InRange(2, 4));
        Assert.That(car.IsHunting, Is.False);
        Assert.That(game.Police.HasNewWreck);
        Assert.That(game.Police.Heat.Progress, Is.GreaterThan(heat + 0.4f));
        Assert.That(game.CountCarParts(), Is.GreaterThan(3));
        Assert.That(game.Night.Career.Respect.Tonight, Is.GreaterThanOrEqualTo(TestData.ProgressSettings.Wreck));

        // The wreck rolls to a stop before others arrive, and gets cleared away as soon as nobody can see it.
        game.Run(seconds: 5.5f, _ => 0f);
        Assert.That(car.Vehicle.Body.LinearVelocity.Length(), Is.LessThan(1f));
        game.HidePlayer();
        game.Run(seconds: 5f, _ => 0f);
        Assert.That(car.IsWrecked && car.Vehicle.IsActive, Is.False);
    }

    [Test]
    public void ThePoliceOnlyWrecksWithTheHelpOfThePlayer()
    {
        var game = new Chase(seed: 1);
        game.StartPursuit();
        var car = game.PatrolCar;

        for (var i = 0; i < 10; i++)
        {
            game.StopPoliceSuddenly();
        }

        Assert.That(car.Damage, Is.Zero);
    }

    [Test]
    public void APoliceCarOnItsRoofIsAWreck()
    {
        var game = new Chase(seed: 1);
        game.StartPursuit();
        var car = game.PatrolCar;
        game.TurnPoliceOver();
        game.Run(seconds: 4f, _ => 0f);

        Assert.That(car.IsWrecked);
    }

    [Test]
    public void RoadBlocksAppearOutOfSightAndAlwaysLeaveAGap()
    {
        var count = 0;
        var spikeCount = 0;
        var narrowest = float.PositiveInfinity;

        for (var seed = 1; seed <= 3; seed++)
        {
            var game = new Chase(seed, HeatTimeForNails, []);
            game.StartPursuit();
            var wasActive = false;

            for (var i = 0; i < 90 * StepsPerSecond; i++)
            {
                game.Step(maxSpeed: 25f);
                var block = game.Police.RoadBlock;

                if (block.IsActive && !wasActive)
                {
                    count++;
                    spikeCount += block.Spikes == null ? 0 : 1;
                    Assert.That(game.Police.HasNewRoadBlock);
                    Assert.That(game.CanPlayerSee(block.Position), Is.False);

                    // The junctions on the way do not count for the distance.
                    Assert.That((block.Position - game.PlayerPosition).Length(), Is.LessThan(350f));
                    Assert.That(game.CountBarriers(), Is.GreaterThanOrEqualTo(2));
                    narrowest = MathF.Min(narrowest, game.GetWidestGap());
                }

                wasActive = block.IsActive;
            }
        }

        TestContext.Out.WriteLine($"{count} road blocks, {spikeCount} with nails, narrowest gap {narrowest:F1} m");
        Assert.That(spikeCount, Is.GreaterThan(0));
        Assert.That(count, Is.GreaterThanOrEqualTo(4));
        Assert.That(narrowest, Is.GreaterThan(TestData.CarSettings.BodyWidth + 0.7f));
    }

    [Test]
    public void ThePlayerBreaksThroughTheBarriers()
    {
        var game = new Chase(seed: 1, heatTime: 1f, []);
        game.StartPursuit();
        game.WaitForRoadBlock();
        var (speed, distance) = game.DriveThroughRoadBlock(speed: 25f);

        TestContext.Out.WriteLine($"{speed:F1} m/s after {distance:F0} m");
        Assert.That(speed, Is.GreaterThan(21f));
        Assert.That(distance, Is.GreaterThan(20f));
    }

    [Test]
    public void NailsFlattenTheTiresUntilThePursuitEnds()
    {
        var game = new Chase(seed: 1, HeatTimeForNails, []);
        game.StartPursuit();
        game.WaitForSpikes();
        game.DriveOverSpikes();
        Assert.That(game.Police.HasFlatTires);
        Assert.That(game.PlayerTireGrip, Is.EqualTo(TestData.PoliceSettings.FlatTireGrip));

        game.Police.Step(isOnDuty: false);
        Assert.That(game.Police.HasFlatTires, Is.False);
        Assert.That(game.PlayerTireGrip, Is.EqualTo(1f));
    }

    [Test]
    public void RoadBlocksGetClearedAfterThePursuit()
    {
        var game = new Chase(seed: 1, heatTime: 1f, []);
        game.StartPursuit();
        game.WaitForRoadBlock();
        game.Police.Step(isOnDuty: false);
        game.HidePlayer();
        game.RunOffDuty(seconds: 2f);

        Assert.That(game.Police.RoadBlock.IsActive, Is.False);
        Assert.That(game.CountBarriers(), Is.Zero);
        Assert.That(game.Police.RoadBlock.Spikes, Is.Null);
    }

    [Test]
    public void ThereAreNoRoadBlocksInTheCanyonOrBelowTheThirdHeatLevel()
    {
        var game = new Chase(seed: 1, heatTime: 1f, []);
        game.StartPursuit();
        game.PlacePlayer(Canyon.Samples[Canyon.Samples.Length / 2], isBackwards: true);
        game.PlacePolice(Canyon.Samples[Canyon.Samples.Length / 2 + 20], isBackwards: true);
        game.Run(seconds: 30f, _ => 22f);
        Assert.That(game.Police.Heat.HasRoadBlocks);
        Assert.That(game.Police.RoadBlock.IsActive, Is.False);

        game = new Chase(seed: 1, heatTime: 10_000f, []);
        game.StartPursuit();
        game.Run(seconds: 60f, _ => 25f);
        Assert.That(game.Police.RoadBlock.IsActive, Is.False);
    }

    [Test]
    public void SuvsOnlyJoinAtTheLastHeatLevel()
    {
        Assert.That(GetHeaviestHunter(heatTime: 10_000f), Is.EqualTo(TestData.CarSettings.Mass));
        Assert.That(
            GetHeaviestHunter(heatTime: 1f),
            Is.EqualTo(TestData.CarSettings.Mass * TestData.PoliceSettings.SuvMass));

        static float GetHeaviestHunter(float heatTime)
        {
            var game = new Chase(seed: 1, heatTime, []);
            game.StartPursuit();
            var heaviest = 0f;

            for (var i = 0; i < 30 * StepsPerSecond; i++)
            {
                game.Step(maxSpeed: 20f);

                foreach (var car in game.Police.Cars)
                {
                    heaviest = MathF.Max(heaviest, car.IsHunting ? car.Vehicle.Settings.Mass : 0f);
                }
            }

            return heaviest;
        }
    }

    [Test]
    public void AtTheLastHeatLevelACarDrivesAheadOfThePlayer()
    {
        var (count, total) = (0, 0);

        for (var seed = 1; seed <= 4; seed++)
        {
            var game = new Chase(seed, heatTime: 1f, []);
            game.StartPursuit();

            for (var i = 0; i < 30 * StepsPerSecond; i++)
            {
                game.Step(maxSpeed: 18f);

                if (game.Police.Pursuit.State == PursuitState.Chase && game.Police.Heat.CanBox && game.PlayerSpeed > 5f)
                {
                    total++;
                    count += game.HasHunterAhead() ? 1 : 0;
                }
            }
        }

        var share = count / (float)total;
        TestContext.Out.WriteLine($"{share:P0} of {total / StepsPerSecond} s with a car ahead");
        Assert.That(share, Is.GreaterThan(0.2f));
    }

    /// <summary>Needs more than a minute in a Release build.</summary>
    [Test]
    [Explicit]
    public void NobodyIsStuckForeverInAnHour()
    {
        const float maxStandstill = 180f;
        var chase = new Chase(seed: 1);
        var longest = chase.GetLongestStandstill(seconds: 3600f, out var pursuits, out var place);
        TestContext.Out.WriteLine($"{pursuits} pursuits, longest standstill {longest:F0} s at {place}");

        Assert.That(pursuits, Is.GreaterThan(5));
        Assert.That(longest, Is.LessThan(maxStandstill));
    }

    [Test]
    public void APursuitBreakerWrecksThePoliceBelowIt()
    {
        var place = TestData.GetStreet(Streets, "Viale Magnum").Samples[60];
        var rack = place.GetPose(0f);
        rack = rack with
        {
            Position = rack.Position + place.Right * 8f,
            Orientation = rack.Orientation * Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.PI / 2f)
        };
        var game = new Chase(seed: 1, heatTime: null, [], PursuitBreakerParts.Create(rack));
        game.StartPursuit();
        game.PlacePolice(place, isBackwards: false);
        var patrol = game.PatrolCar;
        var wrecks = game.Police.WreckCount;

        game.RamRoadside(0);

        Assert.That(patrol.IsWrecked);
        Assert.That(game.Police.WreckCount, Is.EqualTo(wrecks + 1));
    }

    [Test]
    public void ThePoliceKnowsWhoIsInAHidingPlace()
    {
        var game = new Chase(seed: 1);
        game.StartPursuit();
        game.HidePlayer();
        game.Run(seconds: 3f, _ => 0f);
        Assert.That(game.Police.Pursuit.IsHidden, Is.False);

        var place = new HidingPlace(new Pose(game.PlayerPosition, Quaternion.Identity));
        game = new Chase(seed: 1, heatTime: null, [], hidingPlaces: [place]);
        game.StartPursuit();
        game.HidePlayer();
        game.Run(seconds: 3f, _ => 0f);
        Assert.That(game.Police.Pursuit.IsHidden);
    }

    [Test]
    public void ThePoliceDoesNotAllocate()
    {
        var game = new Chase(seed: 2, heatTime: 1f, []);
        game.StartPursuit();
        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < 30 * StepsPerSecond; i++)
        {
            game.Step(maxSpeed: 25f);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    /// <summary>A player, some traffic and a patrol.</summary>
    private sealed class Chase : IWayChooser
    {
        private readonly GameWorld world;
        private readonly CityTraffic traffic;
        private readonly RouteDriver driver;
        private readonly Random random;
        private readonly RiskyDriving risk;

        // Every test needs its own meshes, because their queries are not thread-safe.
        public Chase(int seed, params StaticBox[] obstacles)
            : this(seed, heatTime: null, obstacles)
        {
        }

        public Chase(
            int seed,
            float? heatTime,
            StaticBox[] obstacles,
            StandingObject[]? breaker = null,
            HidingPlace[]? hidingPlaces = null)
        {
            random = new Random(seed);
            var start = new VehicleStart(TestData.CarSettings, Streets.GetStartPose(), Vector3.Zero);
            world = new GameWorld(
                obstacles,
                [
                    start,
                    .. PoliceForce.CreateVehicles(TestData.CarSettings, TestData.PoliceSettings, start.Pose),
                    .. Enumerable.Repeat(start, TestData.TrafficSettings.CarCount)
                ],
                [],
                [Streets.CreateCollision(), RoadProfile.CreateCollision(Canyon), BuildingCollision.Create(Buildings)!],
                Terrain,
                roadside: [.. breaker ?? [], .. RoadBlock.CreateBarriers()]);
            PutPlayerOnStreet();
            traffic = new CityTraffic(
                Map, world, firstVehicle: 1 + PoliceForce.GetCarCount(TestData.PoliceSettings), TestData.TrafficSettings, seed);
            Police = new PoliceForce(
                Map,
                world,
                Player,
                firstVehicle: 1,
                traffic,
                TestData.TrafficSettings,
                TestData.PoliceSettings with { HeatTime = heatTime ?? TestData.PoliceSettings.HeatTime },
                seed)
            {
                Breakers = new PursuitBreakers(world),
                HidingPlaces = hidingPlaces ?? []
            };
            risk = new RiskyDriving(Map, world, Player);
            var workshop = Workshop.Find(Buildings)!;
            Night = new Night(
                risk,
                Police,
                new Hideout(workshop, workshop.CreateGate(), Player),
                new Career(TestData.ProgressSettings, []));
            driver = new RouteDriver(
                Map,
                Player,
                new RouteStyle(
                    RouteStyle.MiddleOfRoad, CornerCut: 8f, LookAhead: 280f, GripUse: 0.7f, float.PositiveInfinity),
                this);
        }

        public PoliceForce Police { get; }

        public Night Night { get; }

        public WorldPosition PlayerPosition => Player.Body.Pose.Position;

        public float PlayerTireGrip => Player.TireGrip;

        public float PlayerSpeed => Player.ForwardSpeed;

        /// <summary>The first active police car, the only one until the heat rises.</summary>
        public PoliceCar PatrolCar
        {
            get
            {
                foreach (var car in Police.Cars)
                {
                    if (car.Vehicle.IsActive)
                    {
                        return car;
                    }
                }

                return Police.Cars[0];
            }
        }

        public Vehicle Patrol => PatrolCar.Vehicle;

        private Vehicle Player => world.Vehicles[0];

        public void PutPlayerOnStreet()
        {
            var place = TestData.GetStreet(Streets, "Laternenstraße").Samples[60];
            Player.Reset(place.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        }

        public int ChooseNext(int way)
        {
            var ways = Map.GetWaysAfter(way);
            int next;

            do
            {
                next = ways[random.Next(ways.Length)];
            }
            while (next == RoadMap.GetOpposite(way) || !Map.IsStreet(next) || Map.IsDeadEnd(next));

            return next;
        }

        /// <returns>How often a police car hits the player who drives at a constant speed.</returns>
        public int CountRams(float seconds, float speed)
        {
            var count = 0;
            var pause = 0;

            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                Step(speed);

                // One crash lasts several steps.
                if (pause-- <= 0 && IsHitByPolice())
                {
                    count++;
                    pause = StepsPerSecond;
                }
            }

            return count;
        }

        public int CountActive()
        {
            var count = 0;

            foreach (var car in Police.Cars)
            {
                count += car.Vehicle.IsActive ? 1 : 0;
            }

            return count;
        }

        public int CountHunters()
        {
            var count = 0;

            foreach (var car in Police.Cars)
            {
                count += car.IsHunting ? 1 : 0;
            }

            return count;
        }

        /// <summary>
        /// Lets the player drive slowly and too fast in turn, and watches everybody who should drive.
        /// </summary>
        public float GetLongestStandstill(float seconds, out int pursuits, out WorldPosition place)
        {
            const float minDistance = 5f;
            const int secondsPerPace = 40;
            var positions = new WorldPosition[world.Vehicles.Length];
            var times = new float[world.Vehicles.Length];
            var longest = 0f;
            pursuits = 0;
            place = default;

            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                var isFast = i / (secondsPerPace * StepsPerSecond) % 2 == 0;
                var result = Step(isFast ? 35f : 15f);
                pursuits += result == PursuitEvent.Started ? 1 : 0;

                if (result == PursuitEvent.Caught || driver.IsLost)
                {
                    HidePlayer();
                }

                // The player is the first vehicle.
                for (var car = 1; car < positions.Length; car++)
                {
                    var vehicle = world.Vehicles[car];
                    var position = vehicle.Body.Pose.Position;
                    var police = car <= Police.Cars.Length ? Police.Cars[car - 1] : null;
                    var mayStand = !vehicle.IsActive || police is { IsWrecked: true } or { IsBlocking: true };

                    if (mayStand || (position - positions[car]).Length() > minDistance)
                    {
                        positions[car] = position;
                        times[car] = 0f;
                        continue;
                    }

                    times[car] += PhysicsWorld.TimeStep;

                    if (times[car] > longest)
                    {
                        longest = times[car];
                        place = position;
                    }
                }
            }

            return longest;
        }

        /// <summary>Moves the player to the street that is the furthest away from the police.</summary>
        public void HidePlayer()
        {
            var police = Patrol.Body.Pose.Position;
            var street = Streets.Streets.ToArray().MaxBy(
                street => (street.Road.Samples[street.Road.Samples.Length / 2].Center - police).Length())!;
            PlacePlayer(street.Road.Samples[street.Road.Samples.Length / 2], isBackwards: false);
        }

        /// <summary>Puts the player into the hideout for a short moment.</summary>
        public void EnterHideout()
        {
            PutPlayerOnStreet();
            Night.Step(PursuitEvent.None, isRacing: false);
            Player.Reset(Night.Hideout.StartPose, Vector3.Zero);
            Player.Input = default;

            for (var i = 0; i < StepsPerSecond / 4; i++)
            {
                world.Step();
                Night.Step(PursuitEvent.None, isRacing: false);
            }
        }

        public void PlacePlayer(in RoadSample sample, bool isBackwards)
        {
            Place(Player, sample, isBackwards);
            driver.Restart();
        }

        public void PlacePolice(in RoadSample sample, bool isBackwards) =>
            Place(Patrol, sample, isBackwards);

        /// <summary>Lets the player drive into an object and away from it for a second.</summary>
        public void RamRoadside(int index)
        {
            var target = world.Roadside[index].Pose;
            var forward = Vector3.Transform(-Vector3.UnitZ, target.Orientation);
            Player.Reset(target with { Position = target.Position + forward * -5f }, forward * 25f);
            Player.Input = default;

            for (var i = 0; i < StepsPerSecond; i++)
            {
                Police.Step(isOnDuty: true);
                world.Step();
                Police.Breakers!.Step();
            }
        }

        /// <returns>What the police does after a crash at a speed that is allowed.</returns>
        public PursuitEvent RamPolice()
        {
            WaitForPatrol();
            var pose = Patrol.Body.Pose;
            var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
            Player.Reset(
                pose with { Position = pose.Position + forward * -6f },
                Patrol.Body.LinearVelocity + forward * 6f);
            Player.Input = default;

            for (var i = 0; i < 3 * StepsPerSecond; i++)
            {
                var result = Police.Step(isOnDuty: true);
                world.Step();

                if (result != PursuitEvent.None)
                {
                    return result;
                }
            }

            return PursuitEvent.None;
        }

        /// <summary>Drives into the standing police car from behind.</summary>
        public void CrashIntoPolice(float speed)
        {
            var pose = Patrol.Body.Pose;
            var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
            Patrol.Reset(pose, Vector3.Zero);
            Player.Reset(pose with { Position = pose.Position + forward * -6f }, forward * speed);
            Player.Input = default;

            for (var i = 0; i < StepsPerSecond / 2; i++)
            {
                var result = Police.Step(isOnDuty: true);
                world.Step();
                Night.Step(result, isRacing: false);
            }
        }

        public void LetPoliceHitPlayer(float speed)
        {
            WaitForPatrol();
            var pose = Patrol.Body.Pose;
            var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
            Player.Reset(pose, Vector3.Zero);
            Player.Input = new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);
            Patrol.Reset(pose with { Position = pose.Position + forward * -6f }, forward * speed);
            var isHit = false;

            for (var i = 0; i < StepsPerSecond; i++)
            {
                Police.Step(isOnDuty: true);
                world.Step();
                isHit |= IsHitByPolice();
            }

            Assert.That(isHit, "The police missed the player.");
        }

        /// <summary>Changes the velocity of the police car like a wall would, far away from the player.</summary>
        public void StopPoliceSuddenly()
        {
            var forward = Vector3.Transform(-Vector3.UnitZ, Patrol.Body.Pose.Orientation);
            Patrol.Reset(Patrol.Body.Pose, forward * 20f);
            Police.Step(isOnDuty: true);
            Patrol.Reset(Patrol.Body.Pose, Vector3.Zero);
            Police.Step(isOnDuty: true);
        }

        public void TurnPoliceOver()
        {
            var pose = Patrol.Body.Pose;
            Patrol.Reset(
                pose with
                {
                    Position = pose.Position + Vector3.UnitY,
                    Orientation = pose.Orientation * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI)
                },
                Vector3.Zero);
        }

        public int CountCarParts()
        {
            var count = 0;

            foreach (ref readonly var fragment in world.Fragments)
            {
                count += fragment.Kind == FragmentKind.CarPart ? 1 : 0;
            }

            return count;
        }

        public bool CanPlayerSee(WorldPosition position) => Visibility.CanSee(world, PlayerPosition, position);

        public int CountBarriers()
        {
            var count = 0;

            for (var i = 0; i < world.Roadside.Length; i++)
            {
                count += world.IsKnockedOver(i) ? 0 : 1;
            }

            return count;
        }

        public void WaitForRoadBlock()
        {
            for (var i = 0; i < 90 * StepsPerSecond && !Police.RoadBlock.IsActive; i++)
            {
                Step(maxSpeed: 25f);
            }

            Assert.That(Police.RoadBlock.IsActive);
        }

        public void WaitForSpikes()
        {
            for (var i = 0; i < 60 * StepsPerSecond && Police.RoadBlock.Spikes == null; i++)
            {
                Step(maxSpeed: 25f);
            }

            Assert.That(Police.RoadBlock.Spikes, Is.Not.Null);
        }

        public void DriveOverSpikes()
        {
            var pose = Police.RoadBlock.Spikes!.Value.Pose;
            var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
            var up = Vector3.UnitY * Vehicle.RecoveryHeight;
            Player.Reset(pose with { Position = pose.Position + (up - forward * 12f) }, forward * 30f);
            Player.Input = default;

            for (var i = 0; i < StepsPerSecond / 2; i++)
            {
                Police.Step(isOnDuty: true);
                world.Step();
            }
        }

        /// <returns>The widest part of the street without police cars and nails in meters.</returns>
        public float GetWidestGap()
        {
            var sample = GetRoadBlockSample();
            var (widest, width) = (0f, 0f);

            for (var across = -sample.Width / 2f; across <= sample.Width / 2f; across += 0.05f)
            {
                var point = sample.Center + sample.Right * across;
                width = IsBlockedByCar(point) || HasSpikes(point) ? 0f : width + 0.05f;
                widest = MathF.Max(widest, width);
            }

            return widest;
        }

        /// <returns>The speed right behind the road block without using the pedals, and how far the car got.</returns>
        public (float Speed, float Distance) DriveThroughRoadBlock(float speed)
        {
            var sample = GetRoadBlockSample();
            var middle = Vector3.Zero;

            for (var i = 0; i < world.Roadside.Length; i++)
            {
                middle += world.IsKnockedOver(i)
                    ? Vector3.Zero
                    : (world.Roadside[i].Pose.Position - sample.Center) / CountBarriers();
            }

            var pose = sample.GetPose(Vehicle.RecoveryHeight);
            var start = pose.Position + (sample.Right * Vector3.Dot(middle, sample.Right) - sample.Forward * 14f);
            Player.Reset(pose with { Position = start }, sample.Forward * speed);
            Player.Input = default;

            for (var i = 0; i < StepsPerSecond; i++)
            {
                world.Step();
            }

            return (Player.ForwardSpeed, (PlayerPosition - start).Length());
        }

        public void RunOffDuty(float seconds)
        {
            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                Police.Step(isOnDuty: false);
                world.Step();
            }
        }

        private static RoadSample GetClosest(WorldPosition position)
        {
            var place = Map.Find(position, Vector3.UnitX);
            return Map.Ways[place.Way].GetSample(place.Sample);
        }

        private RoadSample GetRoadBlockSample() => GetClosest(Police.RoadBlock.Position);

        private bool HasSpikes(WorldPosition point)
        {
            if (Police.RoadBlock.Spikes is not { } spikes)
            {
                return false;
            }

            var offset = Vector3.Transform(
                point - spikes.Pose.Position, Quaternion.Conjugate(spikes.Pose.Orientation));

            return MathF.Abs(offset.X) < spikes.HalfLength;
        }

        private bool IsBlockedByCar(WorldPosition point)
        {
            foreach (var car in Police.Cars)
            {
                var pose = car.Vehicle.Body.Pose;
                var local = Vector3.Transform(point - pose.Position, Quaternion.Conjugate(pose.Orientation));
                var size = car.Vehicle.Settings.BodySize / 2f;

                if (car.IsBlocking && MathF.Abs(local.X) < size.X && MathF.Abs(local.Z) < size.Z)
                {
                    return true;
                }
            }

            return false;
        }

        /// <returns>True if a pursuer drives in front of the player and not beside them.</returns>
        public bool HasHunterAhead()
        {
            var pose = Player.Body.Pose;

            foreach (var car in Police.Cars)
            {
                var offset = Vector3.Transform(
                    car.Vehicle.Body.Pose.Position - pose.Position, Quaternion.Conjugate(pose.Orientation));

                if (car.IsHunting && offset.Z is < -3f and > -20f && MathF.Abs(offset.X) < 3f)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsHitByPolice()
        {
            var minImpulse = Player.Settings.Mass * TestData.PoliceSettings.RammingKmh / 3.6f;

            if (!Player.TryGetHardestContact(out var contact) || contact.Impulse < minImpulse)
            {
                return false;
            }

            foreach (var car in Police.Cars)
            {
                if (car.Vehicle.TryGetHardestContact(out contact) && contact.Impulse > minImpulse &&
                    (car.Vehicle.Body.Pose.Position - Player.Body.Pose.Position).Length() < 6f)
                {
                    return true;
                }
            }

            return false;
        }

        private void WaitForPatrol()
        {
            for (var i = 0; i < 30 * StepsPerSecond && !Patrol.IsActive; i++)
            {
                Step(maxSpeed: 0f);
            }

            Assert.That(Patrol.IsActive);
        }

        private static void Place(Vehicle vehicle, in RoadSample sample, bool isBackwards)
        {
            var pose = sample.GetPose(Vehicle.RecoveryHeight);
            var turn = isBackwards ? Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI) : Quaternion.Identity;
            vehicle.Reset(pose with { Orientation = pose.Orientation * turn }, Vector3.Zero);
        }

        /// <summary>Speeds in front of the patrol until it sees that.</summary>
        public void StartPursuit()
        {
            WaitForPatrol();
            var samples = TestData.GetStreet(Streets, "Viale Magnum").Samples;
            PlacePlayer(samples[40], isBackwards: false);
            PlacePolice(samples[15], isBackwards: false);

            for (var i = 0; i < 20 * StepsPerSecond; i++)
            {
                if (Step(maxSpeed: 35f) == PursuitEvent.Started)
                {
                    return;
                }
            }

            Assert.Fail("Nobody has seen the player.");
        }

        public PursuitEvent Step(float maxSpeed)
        {
            driver.Update(world.Vehicles, maxSpeed);
            traffic.Step(Player.Body.Pose.Position);
            var result = Police.Step(isOnDuty: true);
            world.Step();
            risk.Step();
            Night.Step(result, isRacing: false);

            return result;
        }

        /// <returns>The first event, or none within the time.</returns>
        public PursuitEvent Run(float seconds, Func<float, float> getSpeed)
        {
            for (var i = 0; i < seconds * StepsPerSecond; i++)
            {
                var result = Step(getSpeed((float)i / StepsPerSecond));

                if (result != PursuitEvent.None)
                {
                    TestContext.Out.WriteLine($"{result} after {i / StepsPerSecond} s");
                    return result;
                }
            }

            var distance = (Patrol.Body.Pose.Position - Player.Body.Pose.Position).Length();
            TestContext.Out.WriteLine($"{Police.Pursuit.State}, {distance:F0} m away");

            return PursuitEvent.None;
        }
    }
}
