using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class BurnoutTests
{
    private const int StepsPerSecond = 240;

    private static readonly VehicleInput Burnout = new(Throttle: 1f, Brake: 0f, Steering: 0f, Burnout: true);

    [Test]
    public void OnlyTheRearWheelsSpinAndTheCarStandsStill()
    {
        var world = CreateWorld();
        var vehicle = world.Vehicles[0];
        Drive(world, new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Burnout: true), StepsPerSecond);
        Assert.That(GetSlip(vehicle, wheel: 2), Is.LessThan(0.5f), "Nothing spins without throttle.");
        var before = vehicle.Body.Pose.Position;

        Drive(world, Burnout, 2 * StepsPerSecond);

        Assert.That((vehicle.Body.Pose.Position - before).Length(), Is.LessThan(0.05f));
        Assert.That(GetSlip(vehicle, wheel: 0), Is.LessThan(0.5f));
        Assert.That(GetSlip(vehicle, wheel: 2), Is.GreaterThan(10f));
        Assert.That(GetSlip(vehicle, wheel: 3), Is.GreaterThan(10f));
        Assert.That(vehicle.EngineSpeed, Is.GreaterThan(0.95f * vehicle.Settings.RedlineRpm * MathF.Tau / 60f));
    }

    [Test]
    public void ABurnoutDoesNotChangeTheStart()
    {
        var fullThrottle = Burnout with { Burnout = false };
        var spinning = CreateWorld();
        var waiting = CreateWorld();
        Drive(spinning, Burnout, StepsPerSecond);
        Drive(waiting, new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true), StepsPerSecond);

        Drive(spinning, fullThrottle, 10);
        Assert.That(GetSlip(spinning.Vehicles[0], wheel: 2), Is.GreaterThan(5f), "The tires still slide.");
        Drive(waiting, fullThrottle, 10);
        Drive(spinning, fullThrottle, 2 * StepsPerSecond);
        Drive(waiting, fullThrottle, 2 * StepsPerSecond);

        Assert.That(GetSlip(spinning.Vehicles[0], wheel: 2), Is.LessThan(0.5f));
        Assert.That(
            (spinning.Vehicles[0].Body.Pose.Position - waiting.Vehicles[0].Body.Pose.Position).Length(),
            Is.LessThan(0.001f));
    }

    private static GameWorld CreateWorld()
    {
        var ground = new StaticBox(
            new Pose(new WorldPosition(0, -1, 0), Quaternion.Identity), new Vector3(200f, 1f, 200f));
        var start = new Pose(new WorldPosition(0, Vehicle.RecoveryHeight, 0), Quaternion.Identity);

        return new GameWorld([ground], [new VehicleStart(TestData.CarSettings, start, Vector3.Zero)], []);
    }

    private static void Drive(GameWorld world, VehicleInput input, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            world.Vehicles[0].Input = input;
            world.Step();
        }
    }

    private static float GetSlip(Vehicle vehicle, int wheel)
    {
        Assert.That(vehicle.TryGetTireContact(wheel, out var contact));

        return contact.SlipSpeed;
    }
}
