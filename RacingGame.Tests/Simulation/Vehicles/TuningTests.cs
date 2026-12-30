using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

/// <summary>Drives the cars that the workshop promises.</summary>
public sealed class TuningTests
{
    private const int StepsPerSecond = 240;

    private static readonly VehicleSettings Stock = TestData.CarSettings;
    private static readonly VehicleInput FullThrottle = new(Throttle: 1f, Brake: 0f, Steering: 0f);

    [Test]
    public void TheStockCarStaysTheSame() =>
        Assert.That(TestData.TuningCatalog.Apply(Stock, new int[TuningCatalog.Parts.Length]), Is.SameAs(Stock));

    [Test]
    public void EveryStageMakesTheCarBetter([Values] TuningPart part)
    {
        var previous = Stock;

        for (var stage = 1; stage <= TuningCatalog.StageCount; stage++)
        {
            var car = Mount((part, stage));
            var (larger, smaller) = part switch
            {
                TuningPart.Engine => (GetTime(previous, 0f, 200f), GetTime(car, 0f, 200f)),
                TuningPart.Turbo => (GetTime(previous, 100f, 200f), GetTime(car, 100f, 200f)),
                TuningPart.Gearbox => (GetTime(previous, 0f, 80f), GetTime(car, 0f, 80f)),
                TuningPart.Tires => (GetLateralAcceleration(car), GetLateralAcceleration(previous)),
                TuningPart.Brakes => (GetBrakingDistance(previous), GetBrakingDistance(car)),
                TuningPart.Suspension => (GetLargestRoll(previous), GetLargestRoll(car)),
                _ => (GetBoostedSpeed(car), GetBoostedSpeed(previous))
            };

            TestContext.Out.WriteLine($"{part} {stage}: {larger:F2} {smaller:F2}");
            Assert.That(larger, Is.GreaterThan(smaller * 1.01f), $"Stage {stage}");
            previous = car;
        }
    }

    [Test]
    public void TheMenuTellsTheTruth([Range(0, TuningCatalog.StageCount)] int stage)
    {
        var car = MountAll(stage);
        var promised = CarPerformance.Of(car);
        var (sprint, passing) = (GetTime(car, 0f, 100f), GetTime(car, 100f, 200f));
        var distance = GetBrakingDistance(car);
        TestContext.Out.WriteLine($"{promised}, driven: {sprint:F2} {passing:F2} {distance:F1}");

        Assert.That(sprint, Is.EqualTo(promised.SprintTime).Within(8).Percent);
        Assert.That(passing, Is.EqualTo(promised.PassingTime).Within(8).Percent);
        Assert.That(distance, Is.EqualTo(promised.BrakingDistance).Within(8).Percent);

        var (world, driver) = CreateWorld(car, speedKmh: car.TopSpeedKmh - 20f);
        driver.Input = FullThrottle;
        Simulate(world, seconds: 40f);
        Assert.That(driver.ForwardSpeed * 3.6f, Is.EqualTo(promised.TopSpeedKmh).Within(4).Percent);
    }

    [Test]
    public void TheBestCarStaysOnItsWheels([Values(-1f, 1f)] float steering, [Values(80f, 160f, 250f)] float speedKmh)
    {
        var (world, car) = CreateWorld(MountAll(TuningCatalog.StageCount), speedKmh);
        car.Input = FullThrottle with { Steering = steering };

        for (var i = 0; i < 6 * StepsPerSecond; i++)
        {
            world.Step();
            Assert.That(Vector3.Transform(Vector3.UnitY, car.Body.Pose.Orientation).Y, Is.GreaterThan(0.9f));
        }
    }

    [Test]
    public void ACatalogWithoutAllStagesIsRejected()
    {
        var parts = TuningCatalog.Parts.ToArray().ToDictionary(
            part => part, _ => Enumerable.Repeat(new TuningStage { Price = 1 }, TuningCatalog.StageCount).ToArray());
        Assert.That(() => new TuningCatalog(parts), Throws.Nothing);

        parts[TuningPart.Tires] = parts[TuningPart.Tires][1..];
        Assert.That(() => new TuningCatalog(parts), Throws.ArgumentException.With.Message.Contains("Tires"));
        parts.Remove(TuningPart.Tires);
        Assert.That(() => new TuningCatalog(parts), Throws.ArgumentException);
    }

    private static VehicleSettings Mount(params (TuningPart Part, int Stage)[] parts)
    {
        var stages = new int[TuningCatalog.Parts.Length];

        foreach (var (part, stage) in parts)
        {
            stages[(int)part] = stage;
        }

        return TestData.TuningCatalog.Apply(Stock, stages);
    }

    private static VehicleSettings MountAll(int stage) =>
        Mount([.. TuningCatalog.Parts.ToArray().Select(part => (part, stage))]);

    private static float GetTime(VehicleSettings settings, float fromKmh, float toKmh)
    {
        var (world, car) = CreateWorld(settings, fromKmh);
        car.Input = FullThrottle;
        var steps = 0;

        while (car.ForwardSpeed * 3.6f < toKmh && steps < 60 * StepsPerSecond)
        {
            world.Step();
            steps++;
        }

        return (float)steps / StepsPerSecond;
    }

    private static float GetBrakingDistance(VehicleSettings settings)
    {
        var (world, car) = CreateWorld(settings, speedKmh: 100f);
        car.Input = new VehicleInput(Throttle: 0f, Brake: 1f, Steering: 0f);

        for (var i = 0; i < 10 * StepsPerSecond && car.ForwardSpeed > 0.1f; i++)
        {
            world.Step();
        }

        return -(float)car.Body.Pose.Position.Z;
    }

    /// <returns>The lateral acceleration in a long curve in m/s².</returns>
    private static float GetLateralAcceleration(VehicleSettings settings)
    {
        var (world, car) = CreateWorld(settings, speedKmh: 120f);
        car.Input = new VehicleInput(Throttle: 0.3f, Brake: 0f, Steering: 1f);
        Simulate(world, seconds: 1.5f);

        return car.Body.LinearVelocity.Length() * MathF.Abs(car.Body.AngularVelocity.Y);
    }

    private static float GetLargestRoll(VehicleSettings settings)
    {
        var (world, car) = CreateWorld(settings, speedKmh: 100f);
        car.Input = new VehicleInput(Throttle: 0.3f, Brake: 0f, Steering: 1f);
        var roll = 0f;

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            roll = MathF.Max(roll, MathF.Abs(Vector3.Transform(Vector3.UnitX, car.Body.Pose.Orientation).Y));
        }

        return roll;
    }

    /// <returns>The speed after a full boost from 100 km/h in m/s.</returns>
    private static float GetBoostedSpeed(VehicleSettings settings)
    {
        var (world, car) = CreateWorld(settings, speedKmh: 100f);
        car.AddBoost(1f);
        car.Input = FullThrottle with { Boost = true };

        while (car.BoostAmount > 0f)
        {
            world.Step();
        }

        return car.ForwardSpeed;
    }

    private static void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
        }
    }

    private static (GameWorld World, Vehicle Car) CreateWorld(VehicleSettings settings, float speedKmh)
    {
        var pose = new Pose(new WorldPosition(0, Vehicle.RecoveryHeight, 0), Quaternion.Identity);
        var world = new GameWorld([], [new VehicleStart(settings, pose, Vector3.Zero)], []);
        Simulate(world, seconds: 1f);
        var car = world.Vehicles[0];
        var height = car.Body.Pose.Position.Y;
        car.Reset(
            new Pose(new WorldPosition(0, height, 0), Quaternion.Identity), new Vector3(0f, 0f, -speedKmh / 3.6f));

        return (world, car);
    }
}
