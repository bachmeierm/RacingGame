using System.Numerics;
using NUnit.Framework;
using RacingGame.Effects;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class ExhaustTests
{
    private const int StepsPerSecond = 240;

    private static readonly VehicleInput FullThrottle = new(Throttle: 1f, Brake: 0f, Steering: 0f);

    private readonly ParticleInstance[] flames = new ParticleInstance[Exhaust.MaxFlameCount];

    private ParticleSystem particles = null!;
    private GameWorld world = null!;
    private Vehicle car = null!;
    private Exhaust exhaust = null!;

    [Test]
    public void TheBoostBurnsBlueBehindTheCar()
    {
        CreateCar(speedKmh: 220f);
        car.Input = FullThrottle;
        Simulate(seconds: 2f);
        AssertNoFlames();

        car.Input = FullThrottle with { Boost = true };
        Simulate(seconds: 0.3f);
        Assert.That(car.IsBoosting);

        var origin = car.Body.Pose.Position;
        var count = exhaust.WriteFlames(origin, interpolationAmount: 1f, flames);
        Assert.That(count, Is.Positive);

        foreach (var flame in flames.AsSpan(0, count))
        {
            // The car drives towards -Z.
            Assert.That(flame.Position.Z, Is.GreaterThan(car.Settings.BodyLength / 2f));
            Assert.That(flame.Color.Z, Is.GreaterThan(flame.Color.X));
        }

        Assert.That(exhaust.TryGetLight(origin, interpolationAmount: 1f, out var light));
        Assert.That(light.Color.Z, Is.GreaterThan(2f * light.Color.X));

        car.Input = FullThrottle;
        Simulate(seconds: 0.5f);
        AssertNoFlames();
    }

    [Test]
    public void ShiftingUpWithFullThrottleBackfiresOncePerGear()
    {
        CreateCar(speedKmh: 0f);
        car.Input = FullThrottle;

        Assert.That(CountBackfires(seconds: 8f), Is.EqualTo(car.Gear - 1));
        Assert.That(car.Gear, Is.GreaterThan(3));
    }

    [TestCase(0.6f, true)]
    [TestCase(1f, false)]
    public void LiftingTheThrottleBackfiresOnlyAtHighEngineSpeed(float minEngineSpeed, bool backfires)
    {
        CreateCar(speedKmh: 125f);
        exhaust.Settings = exhaust.Settings with { BackfireMinEngineSpeed = minEngineSpeed };

        // Long enough to reach the right gear and to forget the backfires of shifting.
        car.Input = FullThrottle;
        Simulate(seconds: 1.2f);
        AssertNoFlames();
        var gear = car.Gear;

        car.Input = default;
        Assert.That(CountBackfires(seconds: 0.45f), backfires ? Is.InRange(1, 3) : Is.Zero);
        Assert.That(car.Gear, Is.EqualTo(gear));

        // It only happens once.
        Simulate(seconds: 0.5f);
        Assert.That(CountBackfires(seconds: 1f), Is.Zero);
    }

    [Test]
    public void FlamesDoNotAllocate()
    {
        CreateCar(speedKmh: 220f);
        car.Input = FullThrottle with { Boost = true };
        Simulate(seconds: 1f);
        exhaust.TryGetLight(default, interpolationAmount: 1f, out _);
        exhaust.WriteFlames(default, interpolationAmount: 1f, flames);

        var before = Allocations.StartMeasuring();
        Simulate(seconds: 1f);
        exhaust.TryGetLight(default, interpolationAmount: 1f, out _);
        exhaust.WriteFlames(default, interpolationAmount: 1f, flames);

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
    }

    private void CreateCar(float speedKmh)
    {
        var settings = TestData.CarSettings with { BoostFromSpeed = 1f };
        var pose = new Pose(new WorldPosition(0, 0.4975, 0), Quaternion.Identity);
        world = new GameWorld([], [new VehicleStart(settings, pose, new Vector3(0f, 0f, -speedKmh / 3.6f))], []);
        car = world.Vehicles[0];
        particles = new ParticleSystem();
        exhaust = new Exhaust(car, TestData.ExhaustSettings with { BackfireChance = 1f });
    }

    private void AssertNoFlames()
    {
        Assert.That(exhaust.WriteFlames(default, interpolationAmount: 1f, flames), Is.Zero);
        Assert.That(exhaust.TryGetLight(default, interpolationAmount: 1f, out _), Is.False);
    }

    /// <returns>How often a flame has appeared.</returns>
    private int CountBackfires(float seconds)
    {
        var count = 0;
        var wasBurning = exhaust.WriteFlames(default, interpolationAmount: 1f, flames) > 0;

        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            Step();
            var isBurning = exhaust.WriteFlames(default, interpolationAmount: 1f, flames) > 0;
            count += isBurning && !wasBurning ? 1 : 0;
            wasBurning = isBurning;
        }

        return count;
    }

    private void Simulate(float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            Step();
        }
    }

    private void Step()
    {
        world.Step();
        exhaust.Step(particles);
    }
}
