using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class DriftTests
{
    private const int StepsPerSecond = 240;

    private static readonly VehicleSettings Settings = TestData.CarSettings;

    [Test]
    public void HandbrakeStartsADriftThatThrottleAndSteeringHold(
        [Values(60f, 100f, 150f)] float speedKmh,
        [Values(-1f, 1f)] float steering)
    {
        var (world, car) = CreateDriftingCar(speedKmh, steering);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, steering);
        Simulate(world, seconds: 1.5f);

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            Assert.That(car.IsDrifting);
            Assert.That(-steering * GetSlideDegrees(car), Is.EqualTo(Settings.DriftAngleDegrees).Within(5f));
        }

        // The car follows the curve instead of sliding straight on.
        Assert.That(car.Body.Pose.Position.X * steering, Is.GreaterThan(15));
    }

    [Test]
    public void HandbrakeLetsTheRearSlideWithoutAssist()
    {
        Assert.That(GetLargestSlide(handbrake: false), Is.LessThan(8f));
        Assert.That(GetLargestSlide(handbrake: true), Is.GreaterThan(15f));

        static float GetLargestSlide(bool handbrake)
        {
            var (world, car) = CreateWorld(speedKmh: 100f);
            car.ApplySettings(Settings with { DriftAssist = 0f });
            car.Input = new VehicleInput(Throttle: 0f, Brake: 0f, Steering: -1f, handbrake);
            var largest = 0f;

            for (var i = 0; i < StepsPerSecond; i++)
            {
                world.Step();
                largest = MathF.Max(largest, GetSlideDegrees(car));
            }

            return largest;
        }
    }

    [Test]
    public void SteeringChangesTheAngleOfTheDrift()
    {
        var (world, car) = CreateDriftingCar(speedKmh: 100f, steering: -1f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: -1f);
        Simulate(world, seconds: 1.5f);
        var wideAngle = GetSlideDegrees(car);

        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: -0.5f);
        Simulate(world, seconds: 2f);

        Assert.That(car.IsDrifting);
        Assert.That(GetSlideDegrees(car), Is.EqualTo(wideAngle / 2f).Within(5f));
    }

    [Test]
    public void DriftFadesOutWithThrottleAlone()
    {
        var (world, car) = CreateDriftingCar(speedKmh: 100f, steering: -1f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: -1f);
        Simulate(world, seconds: 1.5f);
        var wideAngle = GetSlideDegrees(car);

        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        Simulate(world, seconds: 0.3f);

        Assert.That(GetSlideDegrees(car), Is.InRange(wideAngle * 0.4f, wideAngle - 3f), "Fades instead of snapping.");

        Simulate(world, seconds: 2.7f);

        Assert.That(car.IsDrifting, Is.False);
        Assert.That(MathF.Abs(GetSlideDegrees(car)), Is.LessThan(3f));
    }

    [TestCase(0f, 0f, TestName = "Releasing the throttle ends the drift")]
    [TestCase(1f, 1f, TestName = "Steering against the curve ends the drift")]
    public void DriftEndsWithoutSwingingToTheOtherSide(float throttle, float steering)
    {
        var (world, car) = CreateDriftingCar(speedKmh: 100f, steering: -1f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: -1f);
        Simulate(world, seconds: 1f);

        car.Input = new VehicleInput(throttle, Brake: 0f, steering);

        for (var i = 0; i < 1.5f * StepsPerSecond; i++)
        {
            world.Step();
            Assert.That(GetSlideDegrees(car), Is.GreaterThan(-10f));
        }

        Assert.That(car.IsDrifting, Is.False);
        Assert.That(GetSlideDegrees(car), Is.LessThan(5f));
    }

    [Test]
    public void DriverCanSwitchToADriftInTheOtherDirection()
    {
        var (world, car) = CreateDriftingCar(speedKmh: 120f, steering: -1f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 1f, Handbrake: true);
        Simulate(world, seconds: 1.5f);

        Assert.That(car.IsDrifting);
        Assert.That(GetSlideDegrees(car), Is.LessThan(-20f));
    }

    [Test]
    public void SlideToTheOtherSideChangesTheDirectionOfTheDrift()
    {
        var drift = new Drift();
        drift.Update(Settings, new VehicleInput(1f, 0f, -1f, Handbrake: true), slideAngle: 0.3f, forwardSpeed: 25f);
        Assert.That(drift.TargetAngle, Is.GreaterThan(0f));

        // As after a hit by another car.
        drift.Update(Settings, new VehicleInput(1f, 0f, 1f), slideAngle: -0.5f, forwardSpeed: 25f);

        Assert.That(drift.IsActive);
        Assert.That(drift.TargetAngle, Is.LessThan(0f));
    }

    [Test]
    public void CarNeverSpinsAroundWhileTheDriverPlaysWithTheControls([Range(0, 19)] int seed)
    {
        var random = new Random(seed);
        var (world, car) = CreateWorld(speedKmh: 60f + seed * 8f);

        for (var i = 0; i < 20 * StepsPerSecond; i++)
        {
            if (i % 80 == 0)
            {
                car.Input = new VehicleInput(
                    Throttle: random.Next(4) == 0 ? 0f : 1f,
                    Brake: 0f,
                    Steering: random.Next(-1, 2),
                    Handbrake: random.Next(3) == 0,
                    Boost: random.Next(3) == 0);
            }

            world.Step();

            if (car.Body.LinearVelocity.Length() > 10f)
            {
                Assert.That(MathF.Abs(GetSlideDegrees(car)), Is.LessThan(60f));
            }
        }
    }

    [Test]
    public void HandbrakeWithoutSteeringBrakesStraightToAStop()
    {
        var (world, car) = CreateWorld(speedKmh: 60f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f, Handbrake: true);
        Simulate(world, seconds: 12f);

        Assert.That(car.Body.LinearVelocity.Length(), Is.LessThan(0.01f));
        Assert.That(car.Body.Pose.Position.X, Is.EqualTo(0).Within(0.1));
    }

    [Test]
    public void DriftingWithBoostDoesNotAllocate()
    {
        var (world, car) = CreateDriftingCar(speedKmh: 100f, steering: -1f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: -1f, Boost: true);
        Simulate(world, seconds: 0.1f);
        Assert.That(car.IsDrifting && car.IsBoosting);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Simulate(world, seconds: 2f);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void HandbrakeGripDecidesHowMuchTheHandbrakeSlowsDown()
    {
        Assert.That(GetSpeedAfterHandbrake(grip: 0.2f) - GetSpeedAfterHandbrake(grip: 0.8f), Is.GreaterThan(2f));

        static float GetSpeedAfterHandbrake(float grip)
        {
            var (world, car) = CreateWorld(speedKmh: 100f);
            car.ApplySettings(Settings with { HandbrakeGrip = grip });
            car.Input = new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);
            Simulate(world, seconds: 1f);
            return car.ForwardSpeed;
        }
    }

    private static float GetSlideDegrees(Vehicle car) => float.RadiansToDegrees(car.SlideAngle);

    private static (GameWorld World, Vehicle Car) CreateDriftingCar(float speedKmh, float steering)
    {
        var (world, car) = CreateWorld(speedKmh);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, steering, Handbrake: true);
        Simulate(world, seconds: 0.4f);
        return (world, car);
    }

    private static (GameWorld World, Vehicle Car) CreateWorld(float speedKmh)
    {
        var pose = new Pose(new WorldPosition(0, 0.4975, 0), Quaternion.Identity);
        var world = new GameWorld([], [new VehicleStart(Settings, pose, new Vector3(0f, 0f, -speedKmh / 3.6f))], []);
        return (world, world.Vehicles[0]);
    }

    private static void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
        }
    }
}
