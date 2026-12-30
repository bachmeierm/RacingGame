using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Lets the traffic of the shipped quarter drive.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class TrafficTests
{
    private const int StepsPerSecond = 240;

    private static readonly float Mass = TestData.CarSettings.Mass;

    // The player is the first vehicle, followed by the traffic.
    private const int FirstCivilian = 1;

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
    public void TheTrafficFlowsWithoutCrashes([Values(1, 7)] int seed)
    {
        var world = CreateWorld(TestData.TrafficSettings.CarCount);
        var traffic = new CityTraffic(Map, world, FirstCivilian, TestData.TrafficSettings, seed);

        // The player blocks a lane in the middle of the city.
        var place = TestData.GetStreet(Streets, "Viale Magnum").Samples[60];
        var pose = place.GetPose(Vehicle.RecoveryHeight);
        world.Vehicles[0].Reset(
            pose with { Position = pose.Position + place.Right * (place.Width / 4f) }, Vector3.Zero);
        world.Vehicles[0].Input = new VehicleInput(0f, 0f, 0f, Handbrake: true);
        var distances = new float[world.Vehicles.Length];
        var times = new float[world.Vehicles.Length];
        const int seconds = 300;

        // Cars that wait in a junction get bumped a little, up to 8.4 km/h with the seeds 1 to 10.
        const float maxImpact = 10f / 3.6f;

        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            traffic.Step(world.Vehicles[0].Body.Pose.Position);
            world.Step();

            for (var car = FirstCivilian; car < distances.Length; car++)
            {
                var vehicle = world.Vehicles[car];
                times[car] += vehicle.IsActive ? PhysicsWorld.TimeStep : 0f;
                distances[car] += vehicle.Body.LinearVelocity.Length() * PhysicsWorld.TimeStep;

                // Nobody may crash.
                var impact = vehicle.TryGetHardestContact(out var contact) ? contact.Impulse / Mass : 0f;
                Assert.That(
                    impact, Is.LessThan(maxImpact),
                    $"Car {car} hits something at {contact.Position} after {i / StepsPerSecond} s");
            }
        }

        var activeCount = times.Sum() / seconds;
        TestContext.Out.WriteLine($"{activeCount:F1} active, {distances.Sum() / times.Sum() * 3.6f:F0} km/h");

        // The averages include all junctions, and the time until a car finds a new place out of sight.
        Assert.That(activeCount, Is.GreaterThan(TestData.TrafficSettings.CarCount / 2f));
        Assert.That(distances.Sum() / times.Sum(), Is.GreaterThan(4f));
    }

    [Test]
    public void CarsNeverAppearOrVanishWhereThePlayerCanSeeThem()
    {
        var world = CreateWorld(TestData.TrafficSettings.CarCount);
        var traffic = new CityTraffic(Map, world, FirstCivilian, TestData.TrafficSettings, seed: 3);
        var player = CreateDriver(world, new RandomWays(seed: 5));
        var wasActive = new bool[world.Vehicles.Length];
        var places = new WorldPosition[world.Vehicles.Length];
        var changes = 0;

        for (var i = 0; i < 180 * StepsPerSecond; i++)
        {
            player.Update(world.Vehicles, maxSpeed: 35f);
            var position = player.Vehicle.Body.Pose.Position;
            traffic.Step(position);

            for (var car = FirstCivilian; car < wasActive.Length; car++)
            {
                var vehicle = world.Vehicles[car];

                if (i > 0 && vehicle.IsActive != wasActive[car])
                {
                    var place = vehicle.IsActive ? vehicle.Body.Pose.Position : places[car];
                    var eye = position + Vector3.UnitY * 2.5f;
                    var offset = place + Vector3.UnitY - eye;
                    Assert.That(offset.Length(), Is.GreaterThan(55f));
                    Assert.That(
                        world.TryCastRay(eye, Vector3.Normalize(offset), offset.Length() - 3f, out _),
                        $"Car {car} is visible after {i / StepsPerSecond} s");
                    changes++;
                }

                wasActive[car] = vehicle.IsActive;
                places[car] = vehicle.Body.Pose.Position;
            }

            world.Step();
        }

        TestContext.Out.WriteLine($"{changes} changes, {wasActive.Count(active => active)} active");
        Assert.That(changes, Is.GreaterThan(20));
    }

    [Test]
    public void ACivilianStopsAfterACrashAndDrivesOnLater()
    {
        var world = CreateWorld(civilianCount: 1);
        var settings = TestData.TrafficSettings with { CarCount = 1 };
        var traffic = new CityTraffic(Map, world, FirstCivilian, settings, seed: 1);
        var civilian = world.Vehicles[FirstCivilian];
        Step(world, traffic, seconds: 3f);
        Assert.That(civilian.ForwardSpeed, Is.GreaterThan(5f));

        // From behind, 40 km/h faster.
        var pose = civilian.Body.Pose;
        var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
        world.Vehicles[0].Reset(
            pose with { Position = pose.Position + forward * -6f }, civilian.Body.LinearVelocity + forward * 11f);
        world.Vehicles[0].Input = new VehicleInput(0f, 0f, 0f, Handbrake: true);
        Step(world, traffic, seconds: 3.5f);
        Assert.That(civilian.Body.LinearVelocity.Length(), Is.LessThan(1f));

        // The player gets out of the way.
        world.Vehicles[0].Reset(Streets.GetStartPose(), Vector3.Zero);
        Step(world, traffic, settings.ShockTime + 6f);
        Assert.That(civilian.IsActive, Is.True);
        Assert.That(civilian.Body.LinearVelocity.Length(), Is.GreaterThan(3f));
    }

    [Test]
    public void AnInactiveCarIsNoObstacleAndStaysWhereItIs([Values] bool isFirst)
    {
        var world = CreateWorld(civilianCount: 1);
        var player = world.Vehicles[isFirst ? 1 : 0];
        var other = world.Vehicles[isFirst ? 0 : 1];
        var sample = TestData.GetStreet(Streets, "Laternenstraße").Samples[30];
        var pose = sample.GetPose(Vehicle.RecoveryHeight);
        player.Reset(pose, Vector3.Zero);
        other.Reset(pose, Vector3.Zero);
        other.Deactivate();
        var place = other.Body.Pose.Position;

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
            Assert.That(player.TryGetHardestContact(out _), Is.False);
        }

        Assert.That((other.Body.Pose.Position - place).Length(), Is.Zero);

        other.Reset(pose with { Position = pose.Position + sample.Right * 3f + Vector3.UnitY }, Vector3.Zero);
        Assert.That(other.IsActive);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
        }

        Assert.That((other.Body.Pose.Position - place).Length(), Is.EqualTo(3f).Within(0.3f));
    }

    [TestCase(-3f, 25f, true)]
    [TestCase(3f, 25f, false)]
    [TestCase(-3f, 10f, false)]
    public void OnlyFastDrivingOnTheWrongSideFillsTheBoost(float across, float speed, bool isRisky)
    {
        var world = CreateWorld(civilianCount: 0);
        var player = world.Vehicles[0];
        var risk = new RiskyDriving(Map, world, player);
        var sample = TestData.GetStreet(Streets, "Laternenstraße").Samples[30];
        var pose = sample.GetPose(Vehicle.RecoveryHeight);
        player.Reset(pose with { Position = pose.Position + sample.Right * across }, sample.Forward * speed);

        for (var i = 0; i < StepsPerSecond / 2; i++)
        {
            world.Step();
            risk.Step();
        }

        Assert.That(risk.IsOncoming, Is.EqualTo(isRisky));
        Assert.That(player.BoostAmount, isRisky ? Is.GreaterThan(0.04f) : Is.Zero);
    }

    [TestCase(2.6f, 1)]
    [TestCase(4.5f, 0)]
    [TestCase(1.5f, 0)]
    public void PassingACarCloselyWithoutTouchingItIsANearMiss(float across, int expectedCount)
    {
        var world = CreateWorld(civilianCount: 1);
        var player = world.Vehicles[0];
        var risk = new RiskyDriving(Map, world, player);
        var samples = TestData.GetStreet(Streets, "Laternenstraße").Samples;
        var pose = samples[20].GetPose(Vehicle.RecoveryHeight);
        player.Reset(pose, samples[20].Forward * 25f);
        world.Vehicles[1].Reset(
            pose with { Position = pose.Position + samples[20].Forward * 12f + samples[20].Right * across },
            Vector3.Zero);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
            risk.Step();
        }

        Assert.That(risk.NearMissCount, Is.EqualTo(expectedCount));
        Assert.That(risk.HasNearMiss, Is.EqualTo(expectedCount > 0));
        Assert.That(
            player.BoostAmount,
            Is.GreaterThanOrEqualTo(expectedCount * TestData.CarSettings.BoostFromNearMiss));
    }

    [Test]
    public void KnockingSomethingOverFillsTheBoost()
    {
        var pose = new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity);
        var bench = new StandingObject(
            RoadsideKind.Bench, pose with { Position = new WorldPosition(0, 0.42, -6) });
        var world = new GameWorld(
            [], [new VehicleStart(TestData.CarSettings, pose, new Vector3(0f, 0f, -10f))], [], roadside: [bench]);
        var risk = new RiskyDriving(Map, world, world.Vehicles[0]);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
            risk.Step();
        }

        Assert.That(world.IsKnockedOver(0));
        Assert.That(
            world.Vehicles[0].BoostAmount, Is.EqualTo(TestData.CarSettings.BoostFromKnockOver).Within(1e-4f));
    }

    [Test]
    public void TheTrafficDoesNotAllocate()
    {
        var world = CreateWorld(TestData.TrafficSettings.CarCount);
        var traffic = new CityTraffic(Map, world, FirstCivilian, TestData.TrafficSettings, seed: 1);
        var risk = new RiskyDriving(Map, world, world.Vehicles[0]);
        traffic.Step(world.Vehicles[0].Body.Pose.Position);
        world.Step();
        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < 30 * StepsPerSecond; i++)
        {
            traffic.Step(world.Vehicles[0].Body.Pose.Position);
            world.Step();
            risk.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    private static void Step(GameWorld world, CityTraffic traffic, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            traffic.Step(world.Vehicles[0].Body.Pose.Position);
            world.Step();
        }
    }

    private static RouteDriver CreateDriver(GameWorld world, IWayChooser chooser) => new(
        Map,
        world.Vehicles[0],
        new RouteStyle(RouteStyle.MiddleOfRoad, CornerCut: 12f, LookAhead: 280f, GripUse: 0.8f, float.PositiveInfinity),
        chooser);

    // Every test needs its own meshes, because their queries are not thread-safe.
    private static GameWorld CreateWorld(int civilianCount)
    {
        var start = new VehicleStart(TestData.CarSettings, Streets.GetStartPose(), Vector3.Zero);

        return new GameWorld(
            [],
            [.. Enumerable.Repeat(start, 1 + civilianCount)],
            [],
            [Streets.CreateCollision(), BuildingCollision.Create(Buildings)!],
            Terrain);
    }

    private sealed class RandomWays(int seed) : IWayChooser
    {
        private readonly Random random = new(seed);

        public int ChooseNext(int way)
        {
            var ways = Map.GetWaysAfter(way);
            int next;

            do
            {
                next = ways[random.Next(ways.Length)];
            }
            while (next == RoadMap.GetOpposite(way) || Map.Ways[next].End == 0);

            return next;
        }
    }
}
