using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class TunedDriverTests
{
    private const int StepsPerSecond = 240;

    /// <summary>A strong engine must not push the car out of the hairpins.</summary>
    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void TheDriverStaysOnTheCanyonRoadWithEveryEngine(int stage)
    {
        var track = Track.CreateCanyon().Files.Load();
        var canyon = new Road(track.Points);
        var car = TestData.TuningCatalog.Apply(
            TestData.CarSettings, [.. Enumerable.Repeat(stage, TuningCatalog.Parts.Length)]);
        var world = new GameWorld(
            [],
            [new VehicleStart(car, canyon.Samples[35].GetPose(Vehicle.RecoveryHeight), Vector3.Zero)],
            [],
            [RoadProfile.CreateCollision(canyon)],
            TerrainFitting.Fit(track.Terrain, canyon, new StreetNetwork(track.Streets!)),
            BreakableRails.CreateParts(canyon),
            TestData.BarrierSettings);
        var driver = new Driver(world.Vehicles[0], new RacingLine(canyon, car, TestData.MaraSettings));
        var steps = 0;

        while (driver.Closest < canyon.Samples.Length - 60)
        {
            driver.Update(DriverOrder.FollowLine);
            world.Step();
            Assert.That(++steps, Is.LessThan(200 * StepsPerSecond), $"Sample {driver.Closest}");

            ref readonly var sample = ref canyon.Samples[driver.Closest];
            var offset = Vector3.Dot(world.Vehicles[0].Body.Pose.Position - sample.Center, sample.Right);
            Assert.That(
                MathF.Abs(offset),
                Is.LessThan((sample.Width - car.BodyWidth) / 2f + 0.05f),
                $"The car leaves the lanes at sample {driver.Closest}.");
        }
    }
}
