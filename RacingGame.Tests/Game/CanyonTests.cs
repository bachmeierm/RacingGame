using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;
using RacingGame.Tests.Simulation.Roads;

namespace RacingGame.Tests.Game;

/// <summary>Checks the shipped canyon, which changes often because it is made by hand in the editor.</summary>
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
}
