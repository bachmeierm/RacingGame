using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Drives through the shipped quarter without buildings.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class RoadMapTests
{
    private static readonly RouteStyle Calm = new(Lane: 0, CornerCut: 0f, LookAhead: 100f, GripUse: 0.4f,
        PassesBelowSpeed: 1f);
    private static readonly RouteStyle Fast = new(RouteStyle.MiddleOfRoad, CornerCut: 12f, LookAhead: 280f,
        GripUse: 0.8f, PassesBelowSpeed: float.PositiveInfinity);

    private static readonly Road Canyon = new(Track.CreateCanyon().Files.Load().Points);
    private static readonly StreetNetwork Streets = new(Track.CreateCanyon().Files.Load().Streets!);
    private static readonly RoadMap Map = new(Streets, Canyon);

    [Test]
    public void EveryPlaceInTheCityCanBeReachedFromEveryOther()
    {
        var cityWays = Streets.Streets.Length * 2;

        for (var from = 0; from < cityWays; from++)
        {
            for (var to = 0; to < cityWays; to++)
            {
                // The only street to the canyon has to be left in the direction of the city.
                if (Map.Ways[from].End == 0 || Map.Ways[to].Start == 0)
                {
                    continue;
                }

                var way = from;
                var count = 0;

                while (way != to || count == 0)
                {
                    var next = Map.GetNext(way, to);
                    Assert.That(next, Is.Not.EqualTo(RoadMap.None), $"{from} to {to}");
                    Assert.That(Map.Ways[next].Start, Is.EqualTo(Map.Ways[way].End));
                    Assert.That(next, Is.Not.EqualTo(RoadMap.GetOpposite(way)));
                    way = next;
                    Assert.That(++count, Is.LessThan(60), $"{from} to {to}");
                }
            }
        }
    }

    [Test]
    public void EveryStreetHasAName()
    {
        for (var i = 0; i < Streets.Streets.Length; i++)
        {
            Assert.That(Streets.Streets[i].Line.Name, Is.Not.Empty, $"Street {i}");
        }
    }

    [Test]
    public void ThePlayerKnowsTheStreetWithoutAllocations()
    {
        var map = new RoadMap(Streets, Canyon, "Canyon");
        var world = new GameWorld(
            [], [new VehicleStart(TestData.CarSettings, Streets.GetStartPose(), Vector3.Zero)], []);
        var player = world.Vehicles[0];
        var location = new PlayerLocation(map, player);
        Assert.That(location.StreetName, Is.EqualTo(Streets.Streets[0].Line.Name));

        player.Reset(Canyon.Samples[1000].GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        location.Step();
        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < 100; i++)
        {
            location.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
        Assert.That(location.StreetName, Is.EqualTo("Canyon"));
    }

    [Test]
    public void ARouteIsAsLongAsItsWays()
    {
        var from = new MapPlace(20, 10);
        var target = new MapPlace(200, 30);
        var distance = Map.Ways[from.Way].Length - Map.Ways[from.Way].GetSample(from.Sample).Distance +
                       Map.Ways[target.Way].GetSample(target.Sample).Distance;

        for (var way = Map.GetNext(from.Way, target.Way); way != target.Way; way = Map.GetNext(way, target.Way))
        {
            distance += Map.Ways[way].Length;
        }

        Assert.That(Map.GetDistance(from, target), Is.EqualTo(distance).Within(0.01f));
    }

    [Test]
    public void APlaceIsFoundOnTheWayInTheDirectionOfTravel([Values(7, 60, 231, 258, 259)] int way)
    {
        var sample = Map.Ways[way].GetSample(40);
        var place = Map.Find(sample.Center + sample.Right * 2f, sample.Forward);

        Assert.That(place.Way, Is.EqualTo(way));
        Assert.That(place.Sample, Is.EqualTo(40).Within(1));
    }

    [Test]
    public void DriversStayOnTheStreets([Values] bool isFast, [Values(1, 2, 3)] int seed)
    {
        var (world, driver) = CreateDrive(isFast ? Fast : Calm, seed);
        var maxSpeed = isFast ? 60f : 14f;
        var distance = 0f;

        for (var i = 0; i < 180 * 240; i++)
        {
            driver.Update(world.Vehicles, maxSpeed);
            world.Step();
            distance += driver.Vehicle.Body.LinearVelocity.Length() * PhysicsWorld.TimeStep;

            var point = driver.Line.Points[driver.Closest];
            var across = Vector3.Dot(driver.Vehicle.Body.Pose.Position - point.Position, point.Right);
            Assert.That(across, Is.InRange(-point.RoomLeft - 1f, point.RoomRight + 1f),
                $"Second {i / 240}, way {driver.Way}, speed {driver.Vehicle.ForwardSpeed}");
        }

        TestContext.Out.WriteLine($"{distance:F0} m");
        Assert.That(distance, Is.GreaterThan(isFast ? 3000f : 1500f));
    }

    [Test]
    public void TheSummitIsConnectedWithTheCityOnBothSides([Values] bool isUphill)
    {
        var canyonUp = RoadMap.GetOpposite(Map.Approach!.Value);
        var passDown = 2 * Array.FindIndex(Streets.Streets.ToArray(), street => street.Line.Name == "Alte Passstraße");
        var way = isUphill ? RoadMap.GetOpposite(passDown) : canyonUp;
        var target = isUphill ? Map.Approach!.Value : passDown;
        var start = Map.Ways[way].GetSample(isUphill ? 60 : Map.Ways[way].SampleCount - 100);
        var world = new GameWorld(
            [],
            [new VehicleStart(TestData.CarSettings, start.GetPose(Vehicle.RecoveryHeight), Vector3.Zero)],
            [],
            [Streets.CreateCollision(), RoadProfile.CreateCollision(Canyon)]);
        var driver = new RouteDriver(Map, world.Vehicles[0], Fast, new WayTo(Map, target));
        var seconds = 0f;

        // To the end of the back road, or from there through the summit into the canyon.
        while (driver.Way != target || driver.IsInTurn || (!isUphill && driver.DistanceToJunction > 40f))
        {
            driver.Update(world.Vehicles, maxSpeed: 60f);
            world.Step();
            seconds += PhysicsWorld.TimeStep;

            var point = driver.Line.Points[driver.Closest];
            var across = Vector3.Dot(driver.Vehicle.Body.Pose.Position - point.Position, point.Right);
            Assert.That(across, Is.InRange(-point.RoomLeft - 1f, point.RoomRight + 1f),
                $"At {driver.Vehicle.Body.Pose.Position}");
            Assert.That(seconds, Is.LessThan(240f), $"At {driver.Vehicle.Body.Pose.Position}");
        }

        TestContext.Out.WriteLine($"{seconds:F0} s");
    }

    [Test]
    public void ADriverPassesACarThatStandsInTheWay([Values] bool isFast)
    {
        var start = TestData.GetStreet(Streets, "Laternenstraße").Samples[20];
        var place = Map.Find(start.Center, start.Forward);
        var way = Map.Ways[place.Way];
        var style = isFast ? Fast : Calm;
        var obstacle = way.GetSample(way.SampleCount / 2);
        var pose = obstacle.GetPose(Vehicle.RecoveryHeight);
        var world = CreateWorld(
            way.GetSample(place.Sample).GetPose(Vehicle.RecoveryHeight),
            pose with { Position = pose.Position + obstacle.Right * style.GetOffset(obstacle.Width) });
        var driver = new RouteDriver(Map, world.Vehicles[0], style, new RandomWays(Map, seed: 1));
        world.Vehicles[1].Input = Input.Standing;

        for (var i = 0; i < 40 * 240; i++)
        {
            driver.Update(world.Vehicles, isFast ? 40f : 14f);
            world.Step();
            Assert.That(world.Vehicles[1].Body.LinearVelocity.Length(), Is.LessThan(1f), $"Hit after {i / 240f} s");
        }

        Assert.That((world.Vehicles[0].Body.Pose.Position - pose.Position).Length(), Is.GreaterThan(50f));
    }

    [Test]
    public void ADriverInFrontOfAWallBacksOff()
    {
        var sample = TestData.GetStreet(Streets, "Laternenstraße").Samples[30];
        var pose = sample.GetPose(Vehicle.RecoveryHeight);
        var wall = new StaticBox(
            pose with { Position = pose.Position + sample.Forward * 2.7f }, new Vector3(4f, 2f, 0.5f));
        var world = new GameWorld(
            [wall],
            [new VehicleStart(TestData.CarSettings, pose, Vector3.Zero)],
            [],
            [Streets.CreateCollision()]);
        var driver = new RouteDriver(Map, world.Vehicles[0], Fast, new RandomWays(Map, seed: 1));
        var farthest = 0f;

        for (var i = 0; i < 10 * 240; i++)
        {
            driver.Update(world.Vehicles, 20f);
            world.Step();
            farthest = MathF.Max(
                farthest, Vector3.Dot(pose.Position - world.Vehicles[0].Body.Pose.Position, sample.Forward));
        }

        Assert.That(farthest, Is.GreaterThan(1f));
    }

    [Test]
    public void ADriverWhoIsStuckLooksBehindBeforeReversing()
    {
        var road = TestData.GetStreet(Streets, "Laternenstraße");
        var stuck = road.Samples.Length / 2;
        var hits = 0;

        // Another car arrives from behind at every moment of the attempts to get free.
        for (var delay = 20; delay <= 100; delay += 5)
        {
            var world = CreateWorld(GetPose(stuck + 6), GetPose(stuck), GetPose(stuck - 25));
            var waiting = new RouteDriver(Map, world.Vehicles[1], Calm, new RandomWays(Map, 1));
            var arriving = new RouteDriver(Map, world.Vehicles[2], Calm, new RandomWays(Map, 1)) { MayPass = false };
            world.Vehicles[0].Input = Input.Standing;
            world.Vehicles[2].Input = Input.Standing;

            for (var i = 0; i < 20 * 240; i++)
            {
                waiting.Update(world.Vehicles, 14f);

                if (i > delay * 24)
                {
                    arriving.Update(world.Vehicles, 14f);
                }

                world.Step();
                hits += world.Vehicles[2].TryGetHardestContact(out _) ? 1 : 0;
            }
        }

        Assert.That(hits, Is.Zero);

        Pose GetPose(int i)
        {
            var sample = road.Samples[i];
            var pose = sample.GetPose(Vehicle.RecoveryHeight);

            return pose with { Position = pose.Position + sample.Right * Calm.GetOffset(sample.Width) };
        }
    }

    [Test]
    public void ADriverStopsWhereTheStreetIsBlocked()
    {
        var road = TestData.GetStreet(Streets, "Laternenstraße");
        var middle = road.Samples[road.Samples.Length / 2];
        var cars = new List<Pose> { road.Samples[20].GetPose(Vehicle.RecoveryHeight) };

        for (var across = -middle.Width / 2f + 1f; across < middle.Width / 2f; across += 2f)
        {
            var pose = middle.GetPose(Vehicle.RecoveryHeight);
            cars.Add(pose with { Position = pose.Position + middle.Right * across });
        }

        var world = CreateWorld([.. cars]);
        var driver = new RouteDriver(Map, world.Vehicles[0], Fast, new RandomWays(Map, seed: 1));

        foreach (var car in world.Vehicles[1..])
        {
            car.Input = Input.Standing;
        }

        for (var i = 0; i < 12 * 240; i++)
        {
            driver.Update(world.Vehicles, 40f);
            world.Step();
        }

        foreach (var car in world.Vehicles[1..])
        {
            Assert.That(car.Body.LinearVelocity.Length(), Is.LessThan(0.5f));
        }
    }

    [Test]
    public void DrivingDoesNotAllocate()
    {
        var (world, driver) = CreateDrive(Fast, seed: 4);
        driver.Update(world.Vehicles, 60f);
        world.Step();
        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < 30 * 240; i++)
        {
            driver.Update(world.Vehicles, 60f);
            world.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    private static (GameWorld World, RouteDriver Driver) CreateDrive(RouteStyle style, int seed)
    {
        var way = new Random(seed).Next(2, Streets.Streets.Length * 2);
        var world = CreateWorld(Map.Ways[way].GetSample(20).GetPose(Vehicle.RecoveryHeight));

        return (world, new RouteDriver(Map, world.Vehicles[0], style, new RandomWays(Map, seed)));
    }

    // Every test needs its own mesh, because its queries are not thread-safe.
    private static GameWorld CreateWorld(params Pose[] cars) => new(
        [],
        [.. cars.Select(pose => new VehicleStart(TestData.CarSettings, pose, Vector3.Zero))],
        [],
        [Streets.CreateCollision()]);

    private static class Input
    {
        public static VehicleInput Standing { get; } = new(0f, 0f, 0f, Handbrake: true);
    }

    private sealed class WayTo(RoadMap map, int target) : IWayChooser
    {
        public int ChooseNext(int way) => map.GetNext(way, target);
    }

    private sealed class RandomWays(RoadMap map, int seed) : IWayChooser
    {
        private readonly Random random = new(seed);

        public int ChooseNext(int way)
        {
            var ways = map.GetWaysAfter(way);
            int next;

            do
            {
                next = ways[random.Next(ways.Length)];
            }
            while (next == RoadMap.GetOpposite(way) || map.Ways[next].End == 0);

            return next;
        }
    }
}
