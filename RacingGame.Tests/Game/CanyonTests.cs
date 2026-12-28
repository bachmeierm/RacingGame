using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;
using RacingGame.Tests.Simulation.Roads;

namespace RacingGame.Tests.Game;

/// <summary>Checks the shipped canyon, which changes often because it is made by hand in the editor.</summary>
/// <remarks>The tests only read the shared road and terrain, so the long drives run at the same time.</remarks>
[Parallelizable(ParallelScope.Children)]
public sealed class CanyonTests
{
    private const int StepsPerSecond = 240;
    private const int StartSample = 10;

    private readonly Road road;
    private readonly HeightField terrain;

    public CanyonTests()
    {
        var track = Track.CreateCanyon().Files.Load();
        road = new Road(track.Points);
        terrain = TerrainFitting.Fit(track.Terrain, road);
    }

    [Test]
    public void AnOpponentChasesASlowerRivalToTheEndWithoutPushingItOffTheRoad()
    {
        var settings = TestData.DriverSettings with { MistakesPerMinute = 0f };
        var world = new GameWorld(
            [],
            [
                new VehicleStart(TestData.CarSettings, road.Samples[10].GetPose(height: 0.5f), Vector3.Zero),
                new VehicleStart(TestData.CarSettings, road.Samples[35].GetPose(height: 0.5f), Vector3.Zero)
            ],
            [],
            [RoadProfile.CreateCollision(road)],
            terrain,
            BreakableRails.CreateParts(road),
            TestData.BarrierSettings);
        var line = new RacingLine(road, TestData.CarSettings, settings);
        var opponent = new Opponent(world.Vehicles[0], world.Vehicles[1], line, settings);
        var rival = new Driver(
            world.Vehicles[1], new RacingLine(road, TestData.CarSettings, settings with { GripUse = 0.7f }));
        var steps = 0;

        while (rival.Closest < road.Samples.Length - 10)
        {
            opponent.Update();
            rival.Update(DriverOrder.FollowLine);
            world.Step();

            var gap = (world.Vehicles[0].Body.Pose.Position - world.Vehicles[1].Body.Pose.Position).Length();
            var place = $"At {road.Samples[rival.Closest].Distance:F0} m.";
            Assert.That(steps++, Is.LessThan(200 * StepsPerSecond), place);
            Assert.That(gap, Is.LessThan(60f), place);
            Assert.That(world.Breaks.Length, Is.Zero, place);
        }
    }

    [Test]
    public void ADriverWhoWasHeldUpBeforeAHairpinDoesNotGetStuckInTheDrift()
    {
        var line = new RacingLine(road, TestData.CarSettings, TestData.DriverSettings);
        var hairpins = 0;

        for (var start = 100; start < line.Points.Length; start++)
        {
            if (line.Points[start].Drift == 0 || line.Points[start - 1].Drift != 0)
            {
                continue;
            }

            hairpins++;
            var pose = road.Samples[start - 90].GetPose(height: 0.5f);
            var world = new GameWorld(
                [],
                [new VehicleStart(TestData.CarSettings, pose, Vector3.Zero)],
                [],
                [RoadProfile.CreateCollision(road)],
                terrain);
            var driver = new Driver(world.Vehicles[0], line);

            while (driver.Closest < start + 20 || line.Points[driver.Closest].Drift != 0)
            {
                // Just fast enough to drift.
                var planned = line.Points[driver.Closest].Speed;
                var isHeldUp = driver.Closest < start + 20;
                driver.Update(isHeldUp
                    ? DriverOrder.FollowLine with { MaxSpeed = planned * 0.82f }
                    : DriverOrder.FollowLine);
                world.Step();

                var speed = world.Vehicles[0].Body.LinearVelocity.Length();
                Assert.That(
                    isHeldUp || speed > planned * 0.83f, $"At {road.Samples[driver.Closest].Distance:F0} m.");
            }
        }

        Assert.That(hairpins, Is.Positive);
    }

    [Test]
    public void TheWholeRoadLiesOnTheTerrain()
    {
        foreach (ref readonly var sample in road.Samples)
        {
            foreach (var side in (ReadOnlySpan<float>)[-20f, 20f])
            {
                var position = sample.Center + sample.Right * side;
                Assert.That(
                    TerrainBrush.TryGetHeight(terrain, position.X, position.Z, out _),
                    $"The terrain ends at {sample.Distance:F0} m.");
            }
        }
    }

    [Test]
    public void AFastCarReachesTheEndOnTheRoad()
    {
        var start = new VehicleStart(
            TestData.CarSettings, road.Samples[StartSample].GetPose(height: 0.5f), Velocity: Vector3.Zero);
        var world = new GameWorld([], [start], [], [RoadProfile.CreateCollision(road)], terrain);
        var car = world.Vehicles[0];
        var driver = new RoadDriver(road, StartSample);
        var steps = 0;

        while (driver.Closest < road.Samples.Length - 15)
        {
            var sample = road.Samples[driver.Closest];
            var place = $"At {sample.Distance:F0} m.";
            Assert.That(steps++, Is.LessThan(240 * StepsPerSecond), $"The car is too slow. {place}");

            driver.Advance(car.Body.Pose.Position);
            car.Input = driver.GetInput(car, driver.GetCurveSpeed(cornering: 9f, braking: 7f), throttle: 1f);
            world.Step();

            var offset = car.Body.Pose.Position - road.Samples[driver.Closest].Center;
            Assert.That(MathF.Abs(Vector3.Dot(offset, sample.Right)), Is.LessThan(sample.Width / 2f), place);
            Assert.That(MathF.Abs(Vector3.Dot(offset, sample.Up)), Is.LessThan(3f), place);
        }

        TestContext.Out.WriteLine($"Driven in {(float)steps / StepsPerSecond:F0} s.");
    }

    /// <summary>Every drive has another pace and start, because equal drives would have equal results.</summary>
    [Test]
    public void TheDriverReachesTheEndCleanlyAndDriftsThroughTheHairpins([Range(0, 9)] int drive)
    {
        const float driftAngle = 15f * MathF.PI / 180f;
        var settings = TestData.DriverSettings with { GripUse = 0.77f + 0.02f * drive };
        var line = new RacingLine(road, TestData.CarSettings, settings);
        var pose = road.Samples[StartSample + drive].GetPose(height: 0.5f);
        pose = pose with { Position = pose.Position + road.Samples[StartSample].Right * (0.5f * drive - 2.25f) };
        var world = new GameWorld(
            [],
            [new VehicleStart(TestData.CarSettings, pose, Vector3.Zero)],
            [],
            [RoadProfile.CreateCollision(road)],
            terrain,
            BreakableRails.CreateParts(road),
            TestData.BarrierSettings);
        var car = world.Vehicles[0];
        var driver = new Driver(car, line);
        var last = line.Points.Length - 1;
        var steps = 0;
        var curves = 0;
        var driftedCurves = 0;
        var hasDrifted = false;

        while (driver.Closest < last - 10)
        {
            var before = line.Points[driver.Closest].Drift;
            driver.Update(DriverOrder.FollowLine);
            world.Step();

            ref readonly var sample = ref road.Samples[driver.Closest];
            var place = $"At {sample.Distance:F0} m.";
            var offset = Vector3.Dot(car.Body.Pose.Position - sample.Center, sample.Right);
            Assert.That(steps++, Is.LessThan(200 * StepsPerSecond), $"The car is too slow. {place}");
            Assert.That(MathF.Abs(offset), Is.LessThan(sample.Width / 2f), place);
            Assert.That(car.TryGetHardestContact(out _), Is.False, place);

            hasDrifted |= before != 0 && MathF.Abs(car.SlideAngle) > driftAngle;

            if (before != 0 && line.Points[driver.Closest].Drift == 0)
            {
                curves++;
                driftedCurves += hasDrifted ? 1 : 0;
                hasDrifted = false;
            }
        }

        Assert.That(curves, Is.Positive);
        Assert.That(driftedCurves, Is.EqualTo(curves));
        TestContext.Out.WriteLine($"Driven in {(float)steps / StepsPerSecond:F0} s.");
    }
}
