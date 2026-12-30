using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Crashes;

public sealed class TakedownTests
{
    private const int StepsPerSecond = 240;
    private const float RightAngle = MathF.PI / 2f;

    // The order of the cars in the world.
    private const int Player = 0;
    private const int Victim = 1;
    private const int Civilian = 2;

    // Everything drives towards -Z.
    [TestCase(0f, 130f, ExpectedResult = TakedownKind.Rear)]
    [TestCase(RightAngle, 130f, ExpectedResult = TakedownKind.TBone)]
    [TestCase(-RightAngle, 130f, ExpectedResult = TakedownKind.TBone)]
    [TestCase(RightAngle, 30f, ExpectedResult = null)]
    public TakedownKind? TheDirectionOfAHitDecides(float victimYaw, float speedKmh) => Run(
        [], CreateCar(0f, 0f, 0f, speedKmh), CreateCar(0f, -12f, victimYaw, speedKmh: 0f));

    [Test]
    public void LandingOnACarIsAVerticalTakedown()
    {
        var player = CreateCar(0f, 0f, 0f, speedKmh: 0f);
        player = player with
        {
            Pose = player.Pose with { Position = player.Pose.Position + Vector3.UnitY * 2f },
            Velocity = new Vector3(0f, -6f, 0f)
        };

        Assert.That(Run([], player, CreateCar(0f, 0f, 0f, speedKmh: 0f)), Is.EqualTo(TakedownKind.Vertical));
    }

    [Test]
    public void ACarIsGroundAlongAWall()
    {
        var wall = new StaticBox(
            new Pose(new WorldPosition(2.1, 2, -200), Quaternion.Identity), new Vector3(1f, 2f, 300f));

        // The player leans against the car, which cannot get away.
        var player = CreateCar(-2f, 0f, yaw: -0.12f, speedKmh: 120f);
        var victim = CreateCar(0f, 0f, yaw: 0f, speedKmh: 120f);

        Assert.That(Run([wall], player, victim), Is.EqualTo(TakedownKind.Grinding));
    }

    [Test]
    public void APushedCarOfTheTrafficTakesSomebodyDown() => Assert.That(
        Run(
            [],
            CreateCar(0f, 0f, 0f, speedKmh: 200f),
            CreateCar(0f, -18f, RightAngle, speedKmh: 0f),
            CreateCar(0f, -9f, 0f, speedKmh: 0f)),
        Is.EqualTo(TakedownKind.TrafficCheck));

    [TestCase(0f)]
    [TestCase(RightAngle)]
    public void ThePlayerDoesNotCrashWhileTheVictimTumbles(float victimYaw)
    {
        var world = new GameWorld(
            [], [CreateCar(0f, 0f, 0f, speedKmh: 220f), CreateCar(0f, -12f, victimYaw, speedKmh: 0f)], []);
        var takedowns = new Takedowns(world, world.Vehicles[Player], Civilian, civilianCount: 0);
        var crash = new PlayerCrash(world, world.Vehicles[Player], TestData.CrashSettings) { Takedowns = takedowns };
        var damage = CreateDamage(world);
        var smallestUp = 1f;
        var highest = 0.0;

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            crash.Control();
            world.Step();
            crash.Step();
            takedowns.Step();

            if (!damage.IsWrecked)
            {
                damage.Step(takedowns);
            }

            var pose = world.Vehicles[Victim].Body.Pose;
            smallestUp = MathF.Min(smallestUp, Vector3.Transform(Vector3.UnitY, pose.Orientation).Y);
            highest = Math.Max(highest, pose.Position.Y);
        }

        Assert.That(damage.IsWrecked);
        Assert.That(crash.Count, Is.Zero);
        Assert.That(highest, Is.GreaterThan(1.2));
        Assert.That(smallestUp, Is.LessThan(0.75f), "The wreck tilts by more than 40°.");
    }

    [TestCase(0f, 0f, 130f, 0f)]
    [TestCase(0f, 0f, 80f, 80f)]
    [TestCase(0.9f, 0f, 130f, 60f)]
    [TestCase(-1f, 0.4f, 130f, 60f)]
    public void AHeadOnCrashIsNoTakedownButWrecksBoth(float offset, float turn, float speedKmh, float victimSpeedKmh)
    {
        var world = new GameWorld(
            [], [CreateCar(0f, 0f, 0f, speedKmh), CreateCar(offset, -12f, MathF.PI + turn, victimSpeedKmh)], []);
        var takedowns = new Takedowns(world, world.Vehicles[Player], Civilian, civilianCount: 0);
        var crash = new PlayerCrash(world, world.Vehicles[Player], TestData.CrashSettings) { Takedowns = takedowns };
        var damage = CreateDamage(world);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            crash.Control();
            world.Step();
            crash.Step();
            takedowns.Step();

            if (!damage.IsWrecked)
            {
                damage.Step(takedowns);
                Assert.That(!damage.IsWrecked || !damage.IsBlamed);
            }
        }

        Assert.That(damage.IsWrecked);
        Assert.That(crash.Count, Is.EqualTo(1));
    }

    [Test]
    public void SomebodyWhoHitsAWallAloneIsNoTakedown()
    {
        var wall = new StaticBox(new Pose(new WorldPosition(0, 2, -20), Quaternion.Identity), new Vector3(9f, 2f, 1f));
        var world = new GameWorld(
            [wall], [CreateCar(0f, 300f, 0f, speedKmh: 0f), CreateCar(0f, 0f, 0f, speedKmh: 120f)], []);
        var damage = CreateDamage(world);

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            damage.Step(takedowns: null);
        }

        Assert.That(world.Vehicles[Victim].Body.LinearVelocity.Length(), Is.LessThan(15f));
        Assert.That(damage.Amount, Is.Zero);
        Assert.That(damage.IsBlamed, Is.False);
    }

    /// <returns>How the player has wrecked the other car, or null if it survives.</returns>
    private static TakedownKind? Run(StaticBox[] boxes, params VehicleStart[] cars)
    {
        var isPushing = boxes.Length > 0;
        var world = new GameWorld(boxes, cars, []);
        var takedowns = new Takedowns(world, world.Vehicles[Player], Civilian, civilianCount: cars.Length - Civilian);
        var damage = CreateDamage(world);

        for (var i = 0; i < 3 * StepsPerSecond; i++)
        {
            // The player steers to the right, where the wall is.
            world.Vehicles[Player].Input = new VehicleInput(Throttle: 0.5f, Brake: 0f, Steering: isPushing ? 0.4f : 0f);
            world.Step();
            takedowns.Step();
            damage.Step(takedowns);

            if (damage.IsWrecked)
            {
                Assert.That(damage.IsBlamed);
                return damage.Kind;
            }
        }

        return null;
    }

    private static RivalDamage CreateDamage(GameWorld world)
    {
        var damage = new RivalDamage(world.Vehicles[Victim], world.Vehicles[Player], TestData.RivalSettings);
        damage.Reset();

        return damage;
    }

    private static VehicleStart CreateCar(float x, float z, float yaw, float speedKmh)
    {
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);

        return new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(x, Vehicle.RecoveryHeight, z), orientation),
            Vector3.Transform(-Vector3.UnitZ, orientation) * (speedKmh / 3.6f));
    }
}
