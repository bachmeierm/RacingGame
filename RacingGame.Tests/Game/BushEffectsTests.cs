using System.Numerics;
using NUnit.Framework;
using RacingGame.Effects;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class BushEffectsTests
{
    [TestCase(NatureKind.Bush, 0f, true)]
    [TestCase(NatureKind.Bush, 3.5f, false)]
    [TestCase(NatureKind.Rock, 0f, false)]
    public void OnlyBushesThatACarTouchesLoseLeaves(NatureKind kind, float side, bool expectsLeaves)
    {
        Assert.That(DriveThrough(kind, side, speed: 40f) > 10, Is.EqualTo(expectsLeaves));
    }

    [Test]
    public void AParkedCarDoesNotWhirlUpLeaves()
    {
        Assert.That(DriveThrough(NatureKind.Bush, side: 0f, speed: 0f), Is.Zero);
    }

    /// <summary>Drives 20 m and passes the object in the middle. A car without speed parks in it.</summary>
    /// <returns>The number of particles.</returns>
    private static int DriveThrough(NatureKind kind, float side, float speed)
    {
        var particles = new ParticleSystem();
        var place = new WorldPosition(side, 0, speed > 0f ? -10 : 0);
        var effects = new BushEffects(particles, [new PlacedNature(kind, Variant: 0, place, Yaw: 0f, Scale: 1f)]);
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity),
            new Vector3(0f, 0f, -speed));
        var world = new GameWorld([], [start], []);
        var steps = 120;
        var before = Allocations.StartMeasuring();

        for (var i = 0; i < steps; i++)
        {
            world.Step();
            effects.Update(world);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);

        return particles.CreateInstances(default).Length;
    }
}
