using System.Numerics;
using NUnit.Framework;
using RacingGame.Effects;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class CrashEffectsTests
{
    private const float FrameTime = 0.01f;

    [Test]
    public void ParticlesDisappearAfterTheirLifetime()
    {
        var particles = new ParticleSystem();
        particles.Add(ParticleKind.Spark, default, Vector3.UnitX, lifetime: 0.1f);
        particles.Add(ParticleKind.Dust, default, Vector3.UnitX, lifetime: 0.3f);
        Assert.That(particles.CreateInstances(default).Length, Is.EqualTo(2));

        Run(particles, frames: 20);
        Assert.That(particles.CreateInstances(default).Length, Is.EqualTo(1));

        Run(particles, frames: 20);
        Assert.That(particles.CreateInstances(default).IsEmpty);
    }

    [Test]
    public void TooManyParticlesReplaceTheOldestWithoutAllocating()
    {
        var particles = new ParticleSystem();
        var before = Allocations.StartMeasuring();

        for (var i = 0; i < ParticleSystem.Capacity + 10; i++)
        {
            particles.Add(ParticleKind.Spark, new WorldPosition(i, 0, 0), Vector3.Zero, lifetime: 1f);
        }

        particles.Update(FrameTime);
        var instances = particles.CreateInstances(default);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(instances.Length, Is.EqualTo(ParticleSystem.Capacity));

        foreach (ref readonly var instance in instances)
        {
            Assert.That(instance.Position.X, Is.GreaterThan(9f));
        }
    }

    [TestCase(0.8f, false)]
    [TestCase(-0.8f, true)]
    public void OnlyScrapingBodiesCreateSparks(float heightAboveWheels, bool hasSparks)
    {
        // The car lies on its roof or stands on its wheels while it slides over the ground.
        var orientation = hasSparks ? Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) : Quaternion.Identity;
        var pose = new Pose(new WorldPosition(0, MathF.Abs(heightAboveWheels), 0), orientation);
        var start = new VehicleStart(TestData.CarSettings, pose, new Vector3(0f, 0f, -30f));
        var world = new GameWorld([], [start], []);
        var particles = new ParticleSystem();
        var effects = new CrashEffects(particles);
        var most = 0;
        var before = 0L;

        for (var i = 0; i < 240; i++)
        {
            if (i == 1)
            {
                before = Allocations.StartMeasuring();
            }

            world.Step();
            effects.Update(world);
            particles.Update(PhysicsWorld.TimeStep);
            most = Math.Max(most, particles.CreateInstances(default).Length);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(most, hasSparks ? Is.InRange(20, ParticleSystem.Capacity - 1) : Is.Zero);
    }

    private static void Run(ParticleSystem particles, int frames)
    {
        for (var i = 0; i < frames; i++)
        {
            particles.Update(FrameTime);
        }
    }
}
