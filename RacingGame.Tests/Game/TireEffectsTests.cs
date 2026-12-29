using System.Numerics;
using NUnit.Framework;
using RacingGame.Effects;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class TireEffectsTests
{
    private const int StepsPerSecond = 240;
    private const float Speed = 30f;

    private ParticleSystem particles = null!;
    private TireEffects effects = null!;

    [SetUp]
    public void SetUp()
    {
        particles = new ParticleSystem();
        effects = new TireEffects(particles, TestData.TireEffectSettings, vehicleCount: 1);
    }

    [Test]
    public void ARollingCarLeavesNothingOnTheRoad()
    {
        var world = CreateWorld(new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f));
        Simulate(world, seconds: 1f);

        Assert.That(effects.CreateSkidMarks(default).IsEmpty);
        Assert.That(particles.CreateInstances(default).IsEmpty);
    }

    [Test]
    public void ALockedWheelLeavesAMarkWithoutGapsAndSmokes()
    {
        var world = CreateWorld(new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true));
        Simulate(world, seconds: 0.5f);
        var before = Allocations.StartMeasuring();
        Simulate(world, seconds: 0.5f);
        var marks = effects.CreateSkidMarks(default);
        var smoke = particles.CreateInstances(default).Length;

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(smoke, Is.GreaterThan(20));

        // The handbrake only locks the wheels at the back, so there are two parallel marks.
        var right = marks.ToArray().Where(mark => mark.Start.X > 0f).ToArray();
        Assert.That(right, Has.Length.EqualTo(marks.Length / 2).Within(1));
        Assert.That(right.Sum(mark => (mark.End - mark.Start).Length()), Is.GreaterThan(15f));

        for (var i = 1; i < right.Length; i++)
        {
            Assert.That(right[i].Start, Is.EqualTo(right[i - 1].End));
            Assert.That(right[i].StartSide, Is.EqualTo(right[i - 1].EndSide));
            Assert.That(right[i].StartOpacity, Is.EqualTo(right[i - 1].EndOpacity));
        }
    }

    [Test]
    public void TiresRaiseDustOnLooseGroundButLeaveNoMarks()
    {
        var world = CreateWorld(new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true), across: 10);
        Simulate(world, seconds: 0.5f);

        Assert.That(effects.CreateSkidMarks(default).IsEmpty);
        Assert.That(particles.CreateInstances(default).Length, Is.GreaterThan(5));
    }

    [Test]
    public void MarksDoNotConnectPlacesAfterAReset()
    {
        var world = CreateWorld(new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true));
        Simulate(world, seconds: 0.3f);
        var count = effects.CreateSkidMarks(default).Length;

        world.Vehicles[0].Reset(CreatePose(across: -2, along: -100), new Vector3(0f, 0f, -Speed));
        Simulate(world, seconds: 0.3f);

        var marks = effects.CreateSkidMarks(default);
        Assert.That(marks.Length, Is.GreaterThan(count));

        foreach (ref readonly var mark in marks)
        {
            Assert.That((mark.End - mark.Start).Length(), Is.LessThan(1.5f));
        }
    }

    [Test]
    public void MarksFadeAfterTheirLifetime()
    {
        effects.Settings = TestData.TireEffectSettings with { SkidMarkLifetime = 1f };
        var world = CreateWorld(new VehicleInput(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true));
        Simulate(world, seconds: 0.3f);
        Assert.That(effects.CreateSkidMarks(default).IsEmpty, Is.False);

        world.Vehicles[0].Input = default;
        Simulate(world, seconds: 1.5f);
        Assert.That(effects.CreateSkidMarks(default).IsEmpty);
    }

    [Test]
    public void TooManyMarksReplaceTheOldest()
    {
        var marks = new SkidMarks(vehicleCount: 1);

        for (var i = 0; i < SkidMarks.Capacity + 100; i++)
        {
            var contact = new TireContact(new WorldPosition(0, 0, -i), Vector3.UnitY, Vector3.Zero, 10f, IsLoose: false);
            marks.Extend(tire: 0, contact, opacity: 1f);
        }

        // Looks at the end and at the start of the mark.
        Assert.That(marks.CreateInstances(new WorldPosition(0, 0, -SkidMarks.Capacity), 1f).IsEmpty, Is.False);
        Assert.That(marks.CreateInstances(new WorldPosition(0, 0, 250), 1f).IsEmpty);
    }

    private static Pose CreatePose(double across, double along) =>
        new(new WorldPosition(across, 20.5, along), Quaternion.Identity);

    /// <summary>Creates a car on a straight road with lanes up to 5 m from the middle and gravel up to 15 m.</summary>
    private static GameWorld CreateWorld(VehicleInput input, double across = 0)
    {
        var side = new RoadSide(RoadShoulder.Gravel, ShoulderWidth: 10f, RoadBarrier.Guardrail, SlopeWidth: 10f);
        var start = new RoadPoint(0, 20, 0, Width: 10f, BankDegrees: 0f, side, side);
        var road = new Road([start, start with { Z = -300 }]);
        var car = new VehicleStart(TestData.CarSettings, CreatePose(across, along: -10), new Vector3(0f, 0f, -Speed));
        var world = new GameWorld([], [car], [], [RoadProfile.CreateCollision(road)]);
        world.Vehicles[0].Input = input;

        return world;
    }

    private void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
            effects.Update(world);
            particles.Update(PhysicsWorld.TimeStep);
        }
    }
}
