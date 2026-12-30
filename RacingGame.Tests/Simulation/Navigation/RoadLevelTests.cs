using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Navigation;

/// <summary>Drives below a bridge that is as low as possible.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class RoadLevelTests
{
    private const int StepsPerSecond = 240;

    // In meters. A truck and the deck need nearly all of it.
    private const float BridgeHeight = 5.5f;

    private const int LowerRoad = 0;
    private const int UpperRoad = 1;

    private static readonly StreetNetwork Streets = CreateStreets();
    private static readonly RoadMap Map = new(Streets);
    private static readonly RoadSample Below = GetMiddle(LowerRoad);
    private static readonly RoadSample Above = GetMiddle(UpperRoad);

    [Test]
    public void ACarAtTheEdgeOfABridgeIsNotOnTheRoadBelow([Values(-1, 1)] int side)
    {
        var place = Above.GetPose(Vehicle.RecoveryHeight).Position + Above.Right * (side * 0.48f * Above.Width);

        Assert.That(Map.Find(place, Above.Forward).Way / 2, Is.EqualTo(UpperRoad));
    }

    [Test]
    public void ACarAtTheEdgeOfTheRoadBelowIsNotOnTheBridge([Values(-1, 1)] int side)
    {
        var place = Below.GetPose(Vehicle.RecoveryHeight).Position + Below.Right * (side * 0.48f * Below.Width);

        Assert.That(Map.Find(place, Below.Forward).Way / 2, Is.EqualTo(LowerRoad));
    }

    [Test]
    public void APlaceOnAMapIsOnTheClosestRoadAtAnyHeight()
    {
        var place = Above.Center + Above.Forward * 20f;

        foreach (var height in (ReadOnlySpan<float>)[-500f, 0f, 500f])
        {
            var found = Map.FindFromAbove(place + Vector3.UnitY * height, Above.Forward);
            Assert.That(found.Way / 2, Is.EqualTo(UpperRoad));
            Assert.That((Map.Ways[found.Way].GetSample(found.Sample).Center - place).Length(), Is.LessThan(1f));
        }
    }

    [Test]
    public void OfficersOnABridgeNeitherHearNorArrestAPlayerBelow()
    {
        var world = CreateWorld(vehicleCount: 2);
        var car = CreatePoliceCar(world, world.Vehicles[1]);
        world.Vehicles[0].Reset(Below.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        world.Vehicles[1].Reset(Above.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        car.Look(isOnDuty: true);

        Assert.That(car.DistanceToPlayer, Is.LessThan(TestData.PoliceSettings.CaughtDistance));
        Assert.That(car.IsSeeing, Is.False);
        Assert.That(car.IsInReach, Is.False);

        // The same distance behind the player.
        var pose = Below.GetPose(Vehicle.RecoveryHeight);
        world.Vehicles[1].Reset(
            pose with { Position = pose.Position + Below.Forward * -BridgeHeight }, Vector3.Zero);
        car.Look(isOnDuty: true);

        Assert.That(car.IsSeeing);
        Assert.That(car.IsInReach);
    }

    [Test]
    public void APursuerDoesNotBrakeForAColleagueOnTheBridge()
    {
        var world = CreateWorld(vehicleCount: 3);
        var (player, pursuer, colleague) = (world.Vehicles[0], world.Vehicles[1], world.Vehicles[2]);
        var pose = Below.GetPose(Vehicle.RecoveryHeight);
        pursuer.Reset(pose with { Position = pose.Position + Below.Forward * -1f }, Below.Forward * 20f);
        player.Reset(pose with { Position = pose.Position + Below.Forward * 25f }, Below.Forward * 20f);
        colleague.Reset(Above.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        var driver = CreatePursuitDriver(pursuer);
        driver.Step(
            world.Vehicles,
            player,
            new Pursuit(TestData.PoliceSettings),
            new PursuitOrder(IsSeeing: true, PursuitPlace.Behind, CanRam: false));

        Assert.That(pursuer.Input.Brake, Is.Zero);
        Assert.That(pursuer.Input.Throttle, Is.GreaterThan(0.5f));
    }

    [Test]
    public void ACarBacksOffBelowAnotherOnTheBridge()
    {
        var pose = Below.GetPose(Vehicle.RecoveryHeight);
        var wall = new StaticBox(
            pose with { Position = pose.Position + Below.Forward * 5.5f }, new Vector3(6f, 1f, 0.3f));
        var world = CreateWorld(vehicleCount: 2, wall);
        var car = world.Vehicles[0];
        car.Reset(pose with { Position = pose.Position + Below.Forward * 2.8f }, Vector3.Zero);
        world.Vehicles[1].Reset(Above.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        world.Vehicles[1].Input = new VehicleInput(0f, 0f, 0f, Handbrake: true);
        var driver = new RouteDriver(
            Map,
            car,
            new RouteStyle(
                RouteStyle.MiddleOfRoad, CornerCut: 0f, LookAhead: 100f, GripUse: 0.7f, float.PositiveInfinity),
            new AnyWay());
        var time = 0f;

        while (car.ForwardSpeed > -1f && time < 20f)
        {
            driver.Update(world.Vehicles, maxSpeed: 20f);
            world.Step();
            time += PhysicsWorld.TimeStep;
        }

        // Behind another car it would wait for 8 s.
        Assert.That(time, Is.LessThan(5f));
    }

    [Test]
    public void ARaceFindsItsGatesOnTheBridge()
    {
        var points = new[] { -14f, 14f }.Select(offset => Above.Center + Above.Forward * offset).ToArray();
        var course = new RaceCourse(
            Map, [.. points.Select(point => new RacePoint((float)point.X, (float)point.Z))], lapCount: 0);

        for (var i = 0; i < points.Length; i++)
        {
            Assert.That(course.Gates[i].Place.Way / 2, Is.EqualTo(UpperRoad));
            Assert.That((course.Gates[i].Pose.Position - points[i]).Length(), Is.LessThan(1f));
        }
    }

    [Test]
    public void ACarBelowAGateDoesNotPassIt()
    {
        var gate = new RaceGate(default, Above.GetPose(0f), Above.Width / 2f);

        Assert.That(gate.Contains(Above.GetPose(Vehicle.RecoveryHeight).Position));
        Assert.That(gate.Contains(Below.GetPose(Vehicle.RecoveryHeight).Position), Is.False);
    }

    private static PoliceCar CreatePoliceCar(GameWorld world, Vehicle vehicle) => new(
        world,
        world.Vehicles[0],
        TestData.PoliceSettings,
        TestData.RivalSettings,
        new Civilian(
            0, vehicle, Map, new JunctionClaims(Map.JunctionCount), TestData.TrafficSettings, new Random(1)),
        CreatePursuitDriver(vehicle),
        isSuv: false);

    private static PursuitDriver CreatePursuitDriver(Vehicle vehicle) =>
        new(Map, vehicle, TestData.PoliceSettings, new Random(1), phase: 0);

    private static GameWorld CreateWorld(int vehicleCount, params StaticBox[] obstacles)
    {
        var start = new VehicleStart(TestData.CarSettings, Below.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);

        return new GameWorld(
            obstacles, [.. Enumerable.Repeat(start, vehicleCount)], [], [Streets.CreateCollision()]);
    }

    /// <summary>A figure eight: a level road below a wide bridge, and two streets that connect them.</summary>
    private static StreetNetwork CreateStreets()
    {
        var side = new RoadSide(RoadShoulder.Hatched, ShoulderWidth: 1f, RoadBarrier.Guardrail, SlopeWidth: 5f);
        var ground = new CountryProfile(BankDegrees: 0f, side, side);
        var bridge = ground with { Structure = RoadStructure.Bridge };
        StreetPoint[] junctions =
        [
            new(0, 0, 200), new(0, 0, -200), new(200, BridgeHeight, 0), new(-200, BridgeHeight, 0)
        ];

        return new StreetNetwork(new StreetPlan(
            junctions,
            [
                new StreetLine(0, 1, 14f, 1f, [new(0, 0, 100, ground), new(0, 0, -100, ground)]),
                new StreetLine(2, 3, 14f, 1f, [new(100, BridgeHeight, 0, bridge), new(-100, BridgeHeight, 0, bridge)]),
                new StreetLine(1, 2, 10f, 2f, []),
                new StreetLine(3, 0, 10f, 2f, [])
            ],
            []));
    }

    private static RoadSample GetMiddle(int street)
    {
        var road = Streets.Streets[street].Road;
        return road.Samples[road.FindClosestSample(new WorldPosition(0, road.Samples[0].Center.Y, 0))];
    }

    private sealed class AnyWay : IWayChooser
    {
        public int ChooseNext(int way) => Map.GetWaysAfter(way)[0];
    }
}
