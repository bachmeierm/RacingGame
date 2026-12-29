using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class FlatTireTests
{
    [Test]
    public void FlatTiresBrakeWorse()
    {
        var input = new VehicleInput(Throttle: 0f, Brake: 1f, Steering: 0f);
        var healthy = Drive(isFlat: false, input, seconds: 1f).ForwardSpeed;
        var flat = Drive(isFlat: true, input, seconds: 1f).ForwardSpeed;
        TestContext.Out.WriteLine($"{healthy:F1} and {flat:F1} m/s");

        Assert.That(flat, Is.GreaterThan(healthy + 1f));
    }

    [Test]
    public void FlatTiresTurnLess()
    {
        var input = new VehicleInput(Throttle: 0.3f, Brake: 0f, Steering: 1f);
        var healthy = GetTurn(Drive(isFlat: false, input, seconds: 1f));
        var flat = GetTurn(Drive(isFlat: true, input, seconds: 1f));
        TestContext.Out.WriteLine($"{healthy:F0} and {flat:F0} degrees");

        Assert.That(flat, Is.LessThan(healthy * 0.85f));

        // The direction of travel, because a sliding car can point anywhere.
        static float GetTurn(Vehicle vehicle)
        {
            var velocity = vehicle.Body.LinearVelocity;
            return float.RadiansToDegrees(MathF.Atan2(MathF.Abs(velocity.X), -velocity.Z));
        }
    }

    [Test]
    public void FlatTiresAreSlowerButStillDrive()
    {
        var input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        var healthy = Drive(isFlat: false, input, seconds: 20f).ForwardSpeed;
        var flat = Drive(isFlat: true, input, seconds: 20f).ForwardSpeed;
        TestContext.Out.WriteLine($"{healthy * 3.6f:F0} and {flat * 3.6f:F0} km/h");

        Assert.That(flat, Is.InRange(20f, healthy - 5f));
    }

    private static Vehicle Drive(bool isFlat, VehicleInput input, float seconds)
    {
        var start = new VehicleStart(
            TestData.CarSettings, new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity), -Vector3.UnitZ * 30f);
        var world = new GameWorld([], [start], []);
        var vehicle = world.Vehicles[0];
        vehicle.Input = input;

        if (isFlat)
        {
            vehicle.TireGrip = TestData.PoliceSettings.FlatTireGrip;
            vehicle.TireResistance = TestData.PoliceSettings.FlatTireResistance;
        }

        for (var i = 0; i < seconds / PhysicsWorld.TimeStep; i++)
        {
            world.Step();
        }

        return vehicle;
    }
}
