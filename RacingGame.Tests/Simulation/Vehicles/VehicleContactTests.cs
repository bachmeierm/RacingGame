using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class VehicleContactTests
{
    [Test]
    public void BothCarsOfACollisionKnowTheirContact()
    {
        // The first car hits the back of the second, which is in front of it towards -Z.
        var world = new GameWorld(
            [],
            [
                CreateStart(z: 0f, speed: 20f),
                CreateStart(z: -8f, speed: 0f)
            ],
            []);

        for (var i = 0; i < 240; i++)
        {
            world.Step();

            if (!world.Vehicles[0].TryGetHardestContact(out var first) || first.Impulse < 1000f)
            {
                continue;
            }

            Assert.That(world.Vehicles[1].TryGetHardestContact(out var second));
            Assert.That(second.Impulse, Is.EqualTo(first.Impulse));
            Assert.That((second.Position - first.Position).Length(), Is.LessThan(0.001f));

            // The first car is pushed back and the second one forward.
            Assert.That(first.Normal.Z, Is.GreaterThan(0.9f));
            Assert.That(second.Normal.Z, Is.LessThan(-0.9f));
            Assert.That((first.Velocity + second.Velocity).Length(), Is.LessThan(0.001f));

            return;
        }

        Assert.Fail("The cars did not collide.");
    }

    private static VehicleStart CreateStart(float z, float speed) => new(
        TestData.CarSettings,
        new Pose(new WorldPosition(0, Vehicle.RecoveryHeight, z), Quaternion.Identity),
        new Vector3(0f, 0f, -speed));
}
