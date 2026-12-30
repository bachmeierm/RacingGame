using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Crashes;

public sealed class PlayerCrashTests
{
    private const int StepsPerSecond = 240;

    private static readonly StaticBox Wall = new(new Pose(new WorldPosition(0, 2, -40), Quaternion.Identity), new Vector3(20f, 2f, 1f));

    [TestCase(25f, ExpectedResult = false)]
    [TestCase(80f, ExpectedResult = true)]
    [TestCase(200f, ExpectedResult = true)]
    public bool AWallEndsAFastDrive(float speedKmh)
    {
        var (world, crash) = Create([Wall], CreateStart(speedKmh));
        Run(world, crash, seconds: 6f);

        return crash.Count > 0;
    }

    [Test]
    public void TheCarGoesBackToThePlayerAfterACrash()
    {
        var (world, crash) = Create([Wall], CreateStart(speedKmh: 120f));
        RunUntilCrash(world, crash);
        var steps = 0;

        while (!Step(world, crash))
        {
            world.Vehicles[0].Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
            crash.Control();
            Assert.That(world.Vehicles[0].Input, Is.EqualTo(default(VehicleInput)));
            steps++;
        }

        Assert.That(steps / (float)StepsPerSecond, Is.EqualTo(TestData.CrashSettings.CrashTime).Within(0.02f));

        crash.End();
        world.Vehicles[0].Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        crash.Control();
        Assert.That(world.Vehicles[0].Input.Throttle, Is.EqualTo(1f));
    }

    [Test]
    public void SeveralCrashesMakeAWreckAndTheWorkshopRepairsIt()
    {
        var (world, crash) = Create([Wall], CreateStart(speedKmh: 120f));
        var count = 0;

        while (!crash.IsWrecked)
        {
            var before = crash.Damage;
            var start = CreateStart(speedKmh: 120f);
            world.Vehicles[0].Reset(start.Pose, start.Velocity);
            RunUntilCrash(world, crash);
            Assert.That(crash.Damage, Is.GreaterThan(before));
            count++;
        }

        Assert.That(count, Is.InRange(3, 8));

        crash.Repair();
        Assert.That(crash.Damage, Is.Zero);
        Assert.That(crash.IsWrecked, Is.False);
    }

    [Test]
    public void WhoHitsTheSideOfAnotherCarWithstandsMoreThanWhoIsHit()
    {
        var other = new VehicleStart(
            TestData.CarSettings,
            new Pose(
                new WorldPosition(0, Vehicle.RecoveryHeight, -20),
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2f)),
            Vector3.Zero);

        var (attack, attacker) = Create([], CreateStart(speedKmh: 130f), other);
        Run(attack, attacker, seconds: 3f);

        // The same collision from the other side.
        var (defense, victim) = Create([], other, CreateStart(speedKmh: 130f));
        Run(defense, victim, seconds: 3f);

        Assert.That(attacker.Count, Is.Zero);
        Assert.That(victim.Count, Is.EqualTo(1));
    }

    [Test]
    public void ScrapingAlongAWallIsNoCrash([Values(100f, 200f)] float speedKmh)
    {
        var wall = new StaticBox(
            new Pose(new WorldPosition(3, 2, -150), Quaternion.Identity), new Vector3(1f, 2f, 200f));
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -0.09f);
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(0, Vehicle.RecoveryHeight, 0), turn),
            Vector3.Transform(-Vector3.UnitZ, turn) * (speedKmh / 3.6f));
        var (world, crash) = Create([wall], start);
        var touches = 0;

        for (var i = 0; i < 3 * StepsPerSecond; i++)
        {
            Step(world, crash);
            touches += world.Vehicles[0].TryGetHardestContact(out _) ? 1 : 0;
        }

        Assert.That(touches, Is.Positive);
        Assert.That(crash.Count, Is.Zero);
    }

    [Test]
    public void SomebodyWhoIsPutElsewhereHasNotCrashed()
    {
        var (world, crash) = Create([Wall], CreateStart(speedKmh: 200f));
        Run(world, crash, seconds: 0.2f);
        world.Vehicles[0].Reset(new Pose(new WorldPosition(0, 0.3, 50), Quaternion.Identity), Vector3.Zero);
        Run(world, crash, seconds: 1f);

        Assert.That(crash.Count, Is.Zero);
    }

    [Test]
    public void ACarOnItsRoofHasCrashed()
    {
        var start = CreateStart(speedKmh: 0f);
        var (world, crash) = Create([], start with
        {
            Pose = new Pose(new WorldPosition(0, 0.8, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI))
        });
        Run(world, crash, seconds: 4f);

        Assert.That(crash.Count, Is.EqualTo(1));
    }

    private static VehicleStart CreateStart(float speedKmh) => new(
        TestData.CarSettings,
        new Pose(new WorldPosition(0, Vehicle.RecoveryHeight, 0), Quaternion.Identity),
        new Vector3(0f, 0f, -speedKmh / 3.6f));

    private static (GameWorld World, PlayerCrash Crash) Create(StaticBox[] boxes, params VehicleStart[] cars)
    {
        var world = new GameWorld(boxes, cars, []);

        return (world, new PlayerCrash(world, world.Vehicles[0], TestData.CrashSettings));
    }

    private static bool Step(GameWorld world, PlayerCrash crash)
    {
        world.Step();

        return crash.Step();
    }

    private static void Run(GameWorld world, PlayerCrash crash, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            Step(world, crash);
        }
    }

    private static void RunUntilCrash(GameWorld world, PlayerCrash crash)
    {
        var count = crash.Count;

        for (var i = 0; crash.Count == count; i++)
        {
            Assert.That(i, Is.LessThan(10 * StepsPerSecond), "The car does not crash.");
            Step(world, crash);
        }
    }
}
