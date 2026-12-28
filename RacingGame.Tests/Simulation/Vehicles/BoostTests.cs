using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class BoostTests
{
    private const float DriftAngle = 0.6f;

    private static readonly VehicleSettings Settings = TestData.CarSettings;

    [Test]
    public void OnlyDriftingAndHighSpeedFillTheBoost()
    {
        var limit = Settings.BoostFromSpeedStartKmh / 3.6f;

        Assert.That(FillForOneSecond(0f, limit - 1f), Is.Zero);
        Assert.That(FillForOneSecond(0f, limit + 1f), Is.EqualTo(Settings.BoostFromSpeed).Within(1).Percent);
        Assert.That(FillForOneSecond(DriftAngle, limit - 1f), Is.EqualTo(Settings.BoostFromDrift).Within(1).Percent);
        Assert.That(FillForOneSecond(-DriftAngle, limit - 1f), Is.EqualTo(Settings.BoostFromDrift).Within(1).Percent);
    }

    [Test]
    public void FullBoostLastsAsLongAsConfiguredAndThenNeedsANewPress()
    {
        var boost = new Boost();
        Update(boost, isRequested: false, seconds: 100f);
        Assert.That(boost.Amount, Is.EqualTo(1f));

        Update(boost, isRequested: true, Settings.BoostDuration - 0.1f);
        Assert.That(boost.IsActive);

        // Drifting on refills it, but the button is still held.
        Update(boost, isRequested: true, seconds: 0.2f);

        for (var i = 0; i < 240; i++)
        {
            boost.Update(Settings, isRequested: true, DriftAngle, speed: 20f);
            Assert.That(boost.IsActive, Is.False);
        }

        Assert.That(boost.Amount, Is.GreaterThan(0f));

        Update(boost, isRequested: false, seconds: 0.01f);
        Update(boost, isRequested: true, seconds: 0.01f);
        Assert.That(boost.IsActive);
    }

    [Test]
    public void TopSpeedWithBoostMatchesTheSettings()
    {
        var car = Drive(Settings with { BoostFromSpeed = 1f, BoostDuration = 20f }, boosts: true, seconds: 19f);

        Assert.That(car.IsBoosting);
        Assert.That(car.ForwardSpeed * 3.6f, Is.EqualTo(Settings.BoostTopSpeedKmh).Within(3).Percent);
    }

    [Test]
    public void BoostIsClearlyFasterThanFullThrottle()
    {
        var settings = Settings with { BoostFromSpeed = 1f };
        var normal = Drive(settings, boosts: false, seconds: 3f);
        var boosted = Drive(settings, boosts: true, seconds: 3f);

        Assert.That(boosted.ForwardSpeed - normal.ForwardSpeed, Is.GreaterThan(20f / 3.6f));
    }

    private static float FillForOneSecond(float driftAngle, float speed)
    {
        var boost = new Boost();

        for (var i = 0; i < 240; i++)
        {
            boost.Update(Settings, isRequested: false, driftAngle, speed);
        }

        return boost.Amount;
    }

    private static void Update(Boost boost, bool isRequested, float seconds)
    {
        for (var i = 0; i < seconds * 240f; i++)
        {
            boost.Update(Settings, isRequested, DriftAngle, speed: 20f);
        }
    }

    /// <summary>Fills the boost at 200 km/h, then drives on with full throttle.</summary>
    private static Vehicle Drive(VehicleSettings settings, bool boosts, float seconds)
    {
        var pose = new Pose(new WorldPosition(0, 0.4975, 0), Quaternion.Identity);
        var world = new GameWorld([], [new VehicleStart(settings, pose, new Vector3(0f, 0f, -200f / 3.6f))], []);
        var car = world.Vehicles[0];
        Simulate(world, seconds: 1.5f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f, Boost: boosts);
        Simulate(world, seconds);
        return car;
    }

    private static void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds * 240f; i++)
        {
            world.Step();
        }
    }
}
