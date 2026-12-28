using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Drivers;

public sealed class DriverTests
{
    private const int StartSample = 10;

    private static readonly Road Road = CreateRoad();
    private static readonly RacingLine Line = new(Road, TestData.CarSettings, TestData.DriverSettings);

    [Test]
    public void TheLineStaysOnTheLanesAndBendsLessThanTheRoad()
    {
        var samples = Road.Samples;
        var center = 0f;
        var line = 0f;

        for (var i = 1; i < samples.Length - 1; i++)
        {
            var offset = Vector3.Dot(Line.Points[i].Position - samples[i].Center, samples[i].Right);
            var limit = (samples[i].Width - TestData.CarSettings.BodyWidth) / 2f - TestData.DriverSettings.EdgeDistance;
            Assert.That(MathF.Abs(offset), Is.LessThan(limit + 0.001f), $"Point {i}");

            center += (samples[i + 1].Forward - samples[i].Forward).LengthSquared();
            line += (Line.Points[i + 1].Forward - Line.Points[i].Forward).LengthSquared();
        }

        Assert.That(line, Is.LessThan(center * 0.85f));
    }

    [Test]
    public void ThePlannedSpeedNeverNeedsMoreThanTheBrakes()
    {
        var points = Line.Points;
        var limit = TestData.CarSettings.BrakingDeceleration * TestData.DriverSettings.GripUse;
        Assert.That(points[^1].Speed, Is.Zero);

        for (var i = 0; i < points.Length - 1; i++)
        {
            var braking = (points[i].Speed * points[i].Speed - points[i + 1].Speed * points[i + 1].Speed) /
                          (2f * (points[i + 1].Distance - points[i].Distance));
            Assert.That(braking, Is.LessThan(limit * 1.01f), $"Point {i}");
        }
    }

    [Test]
    public void ACarBesideTheLineReturnsToItAndStopsAtTheEnd()
    {
        var (world, driver) = CreateDrive(offset: 2.5f);

        for (var i = 0; i < 40 * 240; i++)
        {
            driver.Update(DriverOrder.FollowLine);
            world.Step();
        }

        var car = world.Vehicles[0];
        Assert.That(driver.Closest, Is.GreaterThan(Road.Samples.Length - 10));
        Assert.That(car.Body.LinearVelocity.Length(), Is.LessThan(0.1f));
        Assert.That(
            (car.Body.Pose.Position - Line.Points[driver.Closest].Position).Length(), Is.LessThan(1.5f));
    }

    [Test]
    public void TheSameStartGivesTheSameDriveWithoutAllocations()
    {
        var (firstWorld, first) = CreateDrive(offset: 1f);
        var (secondWorld, second) = CreateDrive(offset: 1f);
        first.Update(DriverOrder.FollowLine);
        firstWorld.Step();
        second.Update(DriverOrder.FollowLine);
        secondWorld.Step();

        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < 10 * 240; i++)
        {
            first.Update(DriverOrder.FollowLine);
            firstWorld.Step();
            second.Update(DriverOrder.FollowLine);
            secondWorld.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
        Assert.That(firstWorld.Vehicles[0].Body.Pose, Is.EqualTo(secondWorld.Vehicles[0].Body.Pose));
    }

    private static (GameWorld World, Driver Driver) CreateDrive(float offset)
    {
        var pose = Road.Samples[StartSample].GetPose(height: 0.5f);
        pose = pose with { Position = pose.Position + Road.Samples[StartSample].Right * offset };
        var world = new GameWorld(
            [], [new VehicleStart(TestData.CarSettings, pose, Vector3.Zero)], [], [RoadProfile.CreateCollision(Road)]);

        return (world, new Driver(world.Vehicles[0], Line));
    }

    /// <returns>A straight, a hairpin to the left with a radius of 20 m and another straight.</returns>
    private static Road CreateRoad()
    {
        var side = new RoadSide(RoadShoulder.Hatched, ShoulderWidth: 0f, RoadBarrier.Guardrail, SlopeWidth: 10f);
        var points = new List<RoadPoint> { CreatePoint(0, 0), CreatePoint(0, -60) };

        for (var i = 0; i <= 6; i++)
        {
            var (sine, cosine) = Math.SinCos(Math.PI * i / 6);
            points.Add(CreatePoint(-20 + 20 * cosine, -120 - 20 * sine));
        }

        points.Add(CreatePoint(-40, -60));
        points.Add(CreatePoint(-40, 0));

        return new Road([.. points]);

        RoadPoint CreatePoint(double x, double z) => new(x, 5, z, Width: 9f, BankDegrees: 0f, side, side);
    }
}
