using System.Numerics;
using NUnit.Framework;
using RacingGame.Audio;
using RacingGame.Effects;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;
using RacingGame.Sound;

namespace RacingGame.Tests.Game;

public sealed class GameSoundsTests
{
    [Test]
    public void AWildDriveIsHeardWithoutAllocating()
    {
        var device = AudioDevice.TryOpen();

        if (device == null)
        {
            Assert.Ignore("This computer has no audio output.");
        }

        var scene = TestData.CreateScene();

        // Tests must not make noise.
        using var sounds = new GameSounds(device, TestData.SoundSettings with { Volume = 0f }, scene);
        var particles = new ParticleSystem();
        var impacts = 0;

        // First it slides sideways, then it lands on its roof.
        var onRoof = scene.Player.Body.Pose with
        {
            Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI)
        };
        scene.Player.Reset(scene.Player.Body.Pose, new Vector3(35f, 0f, -20f));
        scene.Player.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 1f) { Boost = true };
        var before = Allocations.StartMeasuring();

        for (var frame = 0; frame < 600; frame++)
        {
            if (frame == 300)
            {
                scene.Player.Reset(onRoof, new Vector3(0f, 0f, -20f));
            }

            for (var step = 0; step < 2; step++)
            {
                scene.Step();
                scene.StepExhausts(particles);
                sounds.Step(scene);
                impacts += scene.Player.TryGetHardestContact(out _) ? 1 : 0;
            }

            var camera = scene.Player.Body.Pose with { Orientation = Quaternion.Identity };
            const float frameTime = 2f * PhysicsWorld.TimeStep;
            sounds.Update(scene, TestData.TireEffectSettings, 1f, camera, frameTime, gameTime: frameTime);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(impacts, Is.Positive);
    }
}
