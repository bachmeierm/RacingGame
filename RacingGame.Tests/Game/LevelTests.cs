using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

/// <summary>Lets everybody drive on the prototype, where roads lie above each other.</summary>
[Parallelizable(ParallelScope.All)]
public sealed class LevelTests
{
    private const int StepsPerSecond = 240;

    // Roads that are closer than this in meters meet, they do not cross.
    private const float MinLevelHeight = 4.5f;

    private static readonly Track Track = Track.CreatePrototype();
    private static readonly TrackData Data = Track.Files.Load();
    private static readonly Road Approach = new(Data.Points);
    private static readonly StreetNetwork Streets = new(Data.Streets!);
    private static readonly RoadMap Map = new(Streets, Approach);
    private static readonly HeightField Terrain = TerrainFitting.Fit(Data.Terrain, Approach, Streets);
    private static readonly Crossing Bridge = FindCrossing();

    [Test]
    public void TheMapKnowsTheRoadBelowTheCar()
    {
        // Close to junctions, a place can belong to several roads.
        const float junctionDistance = 30f;

        for (var way = 0; way < Map.Ways.Length; way += 2)
        {
            for (var i = 0; i < Map.Ways[way].SampleCount; i++)
            {
                var sample = Map.Ways[way].GetSample(i);

                if (sample.Distance < junctionDistance || sample.Distance > Map.Ways[way].Length - junctionDistance)
                {
                    continue;
                }

                foreach (var across in (ReadOnlySpan<float>)[-0.45f, 0f, 0.45f])
                {
                    var place = sample.Center + sample.Right * (sample.Width * across) + sample.Up * 0.5f;
                    var found = Map.Find(place, sample.Forward);
                    Assert.That(found.Way, Is.EqualTo(way), $"{Map.Ways[way].Name}, {sample.Distance:F0} m, {across}");
                }
            }
        }
    }

    [Test]
    public void TheTrafficFlowsOnAllLevels([Values(1, 2)] int seed)
    {
        var world = CreateWorld(TestData.TrafficSettings.CarCount);
        var traffic = new CityTraffic(Map, world, 1, TestData.TrafficSettings, seed);
        world.Vehicles[0].Reset(Bridge.Lower.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        world.Vehicles[0].Input = new VehicleInput(0f, 0f, 0f, Handbrake: true);
        var (time, distance) = (0f, 0f);
        const int seconds = 60;

        // The same as in the city.
        const float maxImpact = 10f / 3.6f;

        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            traffic.Step(world.Vehicles[0].Body.Pose.Position);
            world.Step();

            foreach (var vehicle in world.Vehicles[1..])
            {
                if (!vehicle.IsActive)
                {
                    continue;
                }

                time += PhysicsWorld.TimeStep;
                distance += vehicle.Body.LinearVelocity.Length() * PhysicsWorld.TimeStep;

                var impact = vehicle.TryGetHardestContact(out var contact)
                    ? contact.Impulse / vehicle.Settings.Mass
                    : 0f;
                Assert.That(impact, Is.LessThan(maxImpact), $"Something at {contact.Position} is hit.");
            }
        }

        Assert.That(time / seconds, Is.GreaterThan(TestData.TrafficSettings.CarCount / 2f));
        Assert.That(distance / time, Is.GreaterThan(8f));
    }

    [Test]
    public void ThePoliceFindsAPlayerOnTheOtherLevel([Values] bool isPlayerAbove)
    {
        var world = CreateWorld(PoliceForce.GetCarCount(TestData.PoliceSettings));
        var traffic = new CityTraffic(Map, world, 1, TestData.TrafficSettings with { CarCount = 0 }, seed: 1);
        var player = world.Vehicles[0];
        var police = new PoliceForce(
            Map,
            world,
            player,
            firstVehicle: 1,
            traffic,
            TestData.TrafficSettings,

            // The way to the other level is so long that the player would have escaped.
            TestData.PoliceSettings with { EscapeTime = 1000f },
            TestData.RivalSettings,
            seed: 1);
        var (own, other) = isPlayerAbove ? (Bridge.Upper, Bridge.Lower) : (Bridge.Lower, Bridge.Upper);
        player.Input = new VehicleInput(0f, 0f, 0f, Handbrake: true);
        Vehicle? patrol = null;

        // Patrols only appear where the player cannot see them, which is nearly everywhere from inside a tunnel.
        var tunnel = Streets.Roads.SelectMany(road => road.Samples.ToArray())
            .First(sample => sample.Structure == RoadStructure.Tunnel);
        player.Reset(tunnel.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);

        for (var i = 0; police.Step(isOnDuty: true) != PursuitEvent.Started; i++)
        {
            Assert.That(i, Is.LessThan(60 * StepsPerSecond), "Nobody has seen the player.");

            // Flashes past the patrol as soon as there is one.
            patrol = police.Cars.ToArray().Select(car => car.Vehicle).FirstOrDefault(car => car.IsActive);

            if (patrol != null)
            {
                var pose = patrol.Body.Pose;
                var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
                player.Reset(pose with { Position = pose.Position + forward * 10f }, forward * 35f);
            }

            world.Step();
        }

        player.Reset(own.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        patrol!.Reset(other.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        var time = 0f;

        while (!IsThere() && time < 120f)
        {
            police.Step(isOnDuty: true);
            world.Step();
            time += PhysicsWorld.TimeStep;
        }

        Assert.That(IsThere());

        bool IsThere()
        {
            var offset = patrol.Body.Pose.Position - own.Center;
            return offset.Length() < 15f && MathF.Abs(offset.Y) < 2f;
        }
    }

    [Test]
    public void ThePoliceDoesNotSearchOnTheWrongLevel()
    {
        var world = CreateWorld(otherCount: 1);
        var car = world.Vehicles[1];
        car.Reset(Bridge.Upper.GetPose(Vehicle.RecoveryHeight), Vector3.Zero);
        var pursuit = new Pursuit(TestData.PoliceSettings);
        var seen = new PoliceObservation(
            IsSeen: true, HasOffended: true, Distance: 10f, Speed: 0f, Bridge.Lower.Center);
        pursuit.Step(seen, heatLevel: 1);

        while (pursuit.State != PursuitState.Search)
        {
            pursuit.Step(seen with { IsSeen = false }, heatLevel: 1);
        }

        var driver = new PursuitDriver(Map, car, TestData.PoliceSettings, new Random(1), phase: 0);
        driver.Start(pursuit.LastKnownPosition, Vector3.Zero);
        driver.Step(
            world.Vehicles,
            world.Vehicles[0],
            pursuit,
            new PursuitOrder(IsSeeing: false, PursuitPlace.Behind, CanRam: false));

        // Whoever has reached the last known place chooses at random.
        var way = Map.Find(Bridge.Upper.Center, Bridge.Upper.Forward).Way;
        var choices = Enumerable.Range(0, 50).Select(_ => ((IWayChooser)driver).ChooseNext(way));
        Assert.That(choices.Distinct().Count(), Is.EqualTo(1));
    }

    [Test]
    public void ATargetOnTheMapIsOnTheRoadBelowTheCursorInTheMountains()
    {
        var highest = Enumerable.Range(0, Map.Ways.Length / 2)
            .Select(index => Map.Ways[index * 2])
            .Select(way => way.GetSample(way.SampleCount / 2))
            .MaxBy(sample => sample.Center.Y);
        var world = CreateWorld(otherCount: 0);
        var guide = new RouteGuide(new PlayerLocation(Map, world.Vehicles[0]));
        guide.SetTarget(highest.Center with { Y = Streets.Origin.Y });

        Assert.That(highest.Center.Y - Streets.Origin.Y, Is.GreaterThan(30));
        Assert.That((guide.Target!.Value - highest.Center).Length(), Is.LessThan(1f));
    }

    // Every test needs its own meshes, because their queries are not thread-safe.
    private static GameWorld CreateWorld(int otherCount)
    {
        var start = new VehicleStart(TestData.CarSettings, Streets.GetStartPose(), Vector3.Zero);
        Road[] roads = [Approach, .. Streets.Roads];

        return new GameWorld(
            BridgePillars.Create(roads, Terrain),
            [start, .. Enumerable.Repeat(start, otherCount)],
            [],
            [
                RoadProfile.CreateCollision(Approach),
                Streets.CreateCollision(),
                TunnelCover.Create(Data.Terrain, Terrain, roads)!.CreateCollision(Data.Terrain)
            ],
            Terrain,
            roadside: RoadBlock.CreateBarriers());
    }

    /// <returns>The place where the middle of one road lies above the middle of another one.</returns>
    private static Crossing FindCrossing()
    {
        Road[] roads = [Approach, .. Streets.Roads];
        var closest = 1f;
        Crossing? crossing = null;

        foreach (var lower in roads)
        {
            foreach (var upper in roads.Where(road => road != lower))
            {
                foreach (var below in lower.Samples)
                {
                    foreach (var above in upper.Samples)
                    {
                        var offset = above.Center - below.Center;
                        var distance = new Vector2(offset.X, offset.Z).Length();

                        if (offset.Y > MinLevelHeight && distance < closest)
                        {
                            closest = distance;
                            crossing = new Crossing(below, above);
                        }
                    }
                }
            }
        }

        return crossing ?? throw new InvalidOperationException("No road crosses another one.");
    }

    private sealed record Crossing(RoadSample Lower, RoadSample Upper);
}
