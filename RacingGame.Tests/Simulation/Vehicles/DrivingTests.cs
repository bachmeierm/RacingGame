using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;
using RacingGame.Tuning;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class DrivingTests
{
    private const int StepsPerSecond = 240;
    private const float DegreesPerRadian = 180f / MathF.PI;

    private static readonly VehicleSettings Settings = TestData.CarSettings;

    [Test]
    public void AccelerationMatchesTheSettings()
    {
        var (world, car) = CreateWorld(speedKmh: 0f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        var steps = 0;

        while (car.ForwardSpeed * 3.6f < 100f && steps < 20 * StepsPerSecond)
        {
            world.Step();
            steps++;
        }

        Assert.That((float)steps / StepsPerSecond, Is.EqualTo(Settings.AccelerationTime).Within(10).Percent);
    }

    [Test]
    public void TopSpeedMatchesTheSettings()
    {
        var (world, car) = CreateWorld(speedKmh: 200f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        Simulate(world, seconds: 60f);

        Assert.That(car.ForwardSpeed * 3.6f, Is.EqualTo(Settings.TopSpeedKmh).Within(10).Percent);
    }

    [Test]
    public void BrakingDistanceMatchesTheSettings()
    {
        var (world, car) = CreateWorld(speedKmh: 100f);
        car.Input = new VehicleInput(Throttle: 0f, Brake: 1f, Steering: 0f);
        var steps = 0;

        while (car.ForwardSpeed > 0.1f && steps++ < 20 * StepsPerSecond)
        {
            world.Step();
        }

        Assert.That(-car.Body.Pose.Position.Z, Is.EqualTo(Settings.BrakingDistance).Within(10).Percent);
    }

    [Test]
    public void BrakeDrivesBackwardsAfterStopping()
    {
        var (world, car) = CreateWorld(speedKmh: 20f);
        car.Input = new VehicleInput(Throttle: 0f, Brake: 1f, Steering: 0f);
        Simulate(world, seconds: 15f);

        Assert.That(-car.ForwardSpeed * 3.6f, Is.EqualTo(Settings.ReverseTopSpeedKmh).Within(10).Percent);
    }

    [Test]
    public void CarRollsToAStopWithoutThrottle()
    {
        var (world, car) = CreateWorld(speedKmh: 50f);
        Simulate(world, seconds: 20f);

        Assert.That(car.Body.LinearVelocity.Length(), Is.LessThan(0.001f));
    }

    [Test]
    public void SteeringTurnsToTheChosenSideEquallyInBothDirections()
    {
        var right = Steer(1f);
        var left = Steer(-1f);

        Assert.That(right.X, Is.GreaterThan(5));
        Assert.That(left.X, Is.EqualTo(-right.X).Within(0.01));
        Assert.That(left.Z, Is.EqualTo(right.Z).Within(0.01));

        static WorldPosition Steer(float steering)
        {
            var (world, car) = CreateWorld(speedKmh: 60f);
            car.Input = new VehicleInput(Throttle: 0.3f, Brake: 0f, steering);
            Simulate(world, seconds: 1.5f);

            return car.Body.Pose.Position;
        }
    }

    [Test]
    public void FullSteeringNeitherSpinsNorTipsOver(
        [Values(60f, 100f, 200f, 240f)] float speedKmh,
        [Values(0f, 0.5f, 1f)] float throttle)
    {
        var (world, car) = CreateWorld(speedKmh);
        car.Input = new VehicleInput(throttle, Brake: 0f, Steering: 1f);

        for (var i = 0; i < 3 * StepsPerSecond; i++)
        {
            world.Step();

            Assert.That(MathF.Abs(GetSlideAngle(car.Body)), Is.LessThan(15f));
            Assert.That(Vector3.Transform(Vector3.UnitY, car.Body.Pose.Orientation).Y, Is.GreaterThan(0.99f));
        }
    }

    [Test]
    public void SlidingCarCatchesItselfWithoutThrottle()
    {
        var (world, car) = CreateWorld(speedKmh: 100f);
        var pose = car.Body.Pose with { Orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 0.5f) };
        car.Reset(pose, car.Body.LinearVelocity);

        Assert.That(MathF.Abs(GetSlideAngle(car.Body)), Is.GreaterThan(25f));

        Simulate(world, seconds: 1.5f);

        Assert.That(MathF.Abs(GetSlideAngle(car.Body)), Is.LessThan(1f));
        Assert.That(car.ForwardSpeed * 3.6f, Is.GreaterThan(60f));
    }

    [Test]
    public void LooseGroundSlowsTheCarDownButLetsItDrive()
    {
        var firm = Drive(CreateWorld(speedKmh: 80f), default, seconds: 2f);
        var loose = Drive(CreateWorldOnLooseGround(speedKmh: 80f), default, seconds: 2f);
        Assert.That(firm.ForwardSpeed - loose.ForwardSpeed, Is.InRange(2f, 4f));

        var throttle = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        var start = Drive(CreateWorldOnLooseGround(speedKmh: 0f), throttle, seconds: 4f);
        Assert.That(start.ForwardSpeed * 3.6f, Is.InRange(30f, 80f));

        var end = Drive(CreateWorldOnLooseGround(speedKmh: 30f), default, seconds: 15f);
        Assert.That(end.Body.LinearVelocity.Length(), Is.LessThan(0.001f));
    }

    [Test]
    public void CurvesAreWiderOnLooseGroundWithoutSpinning([Values(60f, 100f)] float speedKmh)
    {
        var input = new VehicleInput(Throttle: 0.3f, Brake: 0f, Steering: 1f);
        var firm = Drive(CreateWorld(speedKmh), input, seconds: 1.5f);
        var loose = Drive(CreateWorldOnLooseGround(speedKmh), input, seconds: 1.5f);

        Assert.That(loose.Body.Pose.Position.X, Is.InRange(1.0, firm.Body.Pose.Position.X * 0.8));
        Assert.That(MathF.Abs(GetSlideAngle(loose.Body)), Is.LessThan(25f));
    }

    [Test]
    public void ParkedCarDoesNotCreepSidewaysOnASlope()
    {
        // The slope descends to the side of the car.
        const float angle = 20f / DegreesPerRadian;
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, angle);
        var up = Vector3.Transform(Vector3.UnitY, orientation);
        var surface = new WorldPosition(0, 50, 0);

        var slope = new StaticBox(new Pose(surface + -up, orientation), new Vector3(50f, 1f, 50f));
        var start = new VehicleStart(Settings, new Pose(surface + up * 0.5f, orientation), Vector3.Zero);
        var world = new GameWorld([slope], [start], props: []);

        Simulate(world, seconds: 2f);
        var position = world.Vehicles[0].Body.Pose.Position;
        Simulate(world, seconds: 10f);

        Assert.That((world.Vehicles[0].Body.Pose.Position - position).Length(), Is.LessThan(0.001f));
    }

    [Test]
    public void RecoverPutsTheCarBackOnItsWheels(
        [Values(0f, 1.2f, 3f)] float roll,
        [Values(0f, MathF.PI / 2f)] float pitch)
    {
        var (world, car) = CreateWorld(speedKmh: 0f);
        var orientation = Quaternion.CreateFromYawPitchRoll(0.4f, pitch, roll);
        car.Reset(new Pose(new WorldPosition(10, 1, 20), orientation), new Vector3(5f, 0f, 0f));

        car.Recover();
        Simulate(world, seconds: 3f);

        var body = car.Body;
        Assert.That(Vector3.Transform(Vector3.UnitY, body.Pose.Orientation).Y, Is.GreaterThan(0.9999f));
        Assert.That(body.Pose.Position.X, Is.EqualTo(10).Within(0.01));
        Assert.That(body.Pose.Position.Z, Is.EqualTo(20).Within(0.01));
    }

    [Test]
    public void CarKnocksOverAPylonWithoutLosingMuchSpeed()
    {
        var halfSize = new Vector3(0.15f, 0.375f, 0.15f);
        var pylon = new RigidBody(
            new Pose(new WorldPosition(0.3, halfSize.Y, -20), Quaternion.Identity), halfSize, mass: 5f, friction: 0.6f);

        var (world, car) = CreateWorld(speedKmh: 100f, pylon);
        Simulate(world, seconds: 1.5f);

        Assert.That((world.Props[0].Pose.Position - pylon.Pose.Position).Length(), Is.GreaterThan(2f));
        Assert.That(car.ForwardSpeed * 3.6f, Is.GreaterThan(85f));
        Assert.That(MathF.Abs(GetSlideAngle(car.Body)), Is.LessThan(3f));
    }

    [Test]
    public void ExtremeInputsStayValidAndDoNotAllocate()
    {
        var scene = TestData.CreateScene();
        var random = new Random(1);
        scene.World.Step();
        var before = Allocations.StartMeasuring();
        var isValid = true;

        for (var i = 0; i < 60 * StepsPerSecond; i++)
        {
            if (i % 20 == 0)
            {
                scene.Player.Input = new VehicleInput(
                    random.NextSingle() * 2f, random.NextSingle() * 0.5f, random.NextSingle() * 2f - 1f);
            }

            scene.World.Step();

            var body = scene.Player.Body;
            isValid &= float.IsFinite(body.LinearVelocity.Length() + body.AngularVelocity.Length());
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(isValid, Is.True);
    }

    [Test]
    public void AccelerationDoesNotDependOnTheDrivenAxle([Values(0f, 0.5f)] float frontDriveShare)
    {
        var (world, car) = CreateWorld(speedKmh: 0f);
        car.ApplySettings(Settings with { FrontDriveShare = frontDriveShare });
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        Simulate(world, Settings.AccelerationTime);

        Assert.That(car.ForwardSpeed * 3.6f, Is.EqualTo(100f).Within(10).Percent);
    }

    [Test]
    public void NewSettingsApplyWithoutInterruptingTheMovement()
    {
        var (world, car) = CreateWorld(speedKmh: 100f);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0.5f);
        Simulate(world, seconds: 0.5f);
        var before = car.Body;

        car.ApplySettings(Settings with { TopSpeedKmh = 150f, Mass = 2000f });

        Assert.That(car.Body.Pose, Is.EqualTo(before.Pose));
        Assert.That(car.Body.LinearVelocity, Is.EqualTo(before.LinearVelocity));
        Assert.That(car.Body.AngularVelocity, Is.EqualTo(before.AngularVelocity));

        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        Simulate(world, seconds: 40f);

        Assert.That(car.ForwardSpeed * 3.6f, Is.EqualTo(150f).Within(5).Percent);
    }

    [Test]
    public void EveryAllowedCombinationOfSettingsStaysStable([Range(0, 59)] int seed)
    {
        var random = new Random(seed);
        var settings = Settings with { };

        foreach (var setting in Setting.GetAll(typeof(VehicleSettings)))
        {
            // Prefers the ends of the range.
            var share = Math.Clamp(random.NextSingle() * 2f - 0.5f, 0f, 1f);
            setting.SetValue(settings, float.Lerp(setting.Range.Minimum, setting.Range.Maximum, share));
        }

        var (world, car) = CreateWorld(speedKmh: 100f);
        car.ApplySettings(settings);

        for (var i = 0; i < 20 * StepsPerSecond; i++)
        {
            if (i % 60 == 0)
            {
                car.Input = new VehicleInput(
                    random.NextSingle(),
                    random.NextSingle() * 0.7f,
                    random.Next(-1, 2),
                    Handbrake: random.Next(4) == 0,
                    Boost: random.Next(3) == 0);
            }

            world.Step();
            Assert.That(car.Body.LinearVelocity.Length() * 3.6f, Is.LessThan(500f));
            Assert.That(car.Body.Pose.Position.Y, Is.LessThan(20));
        }

        // Left alone, the car has to calm down.
        car.Input = default;
        car.Reset(new Pose(new WorldPosition(0, 2, 0), Quaternion.Identity), Vector3.Zero);
        Simulate(world, seconds: 15f);

        Assert.That(car.Body.LinearVelocity.Length(), Is.LessThan(0.05f));
        Assert.That(car.Body.AngularVelocity.Length(), Is.LessThan(0.05f));
    }

    private static (GameWorld World, Vehicle Car) CreateWorld(float speedKmh, params RigidBody[] props)
    {
        var pose = new Pose(new WorldPosition(0, 0.4975, 0), Quaternion.Identity);
        var start = new VehicleStart(Settings, pose, new Vector3(0f, 0f, -speedKmh / 3.6f));
        var world = new GameWorld([], [start], props);

        return (world, world.Vehicles[0]);
    }

    private static (GameWorld World, Vehicle Car) CreateWorldOnLooseGround(float speedKmh)
    {
        var heights = new float[201 * 201];
        Array.Fill(heights, 1f);

        var pose = new Pose(new WorldPosition(0, 1.4975, 0), Quaternion.Identity);
        var start = new VehicleStart(Settings, pose, new Vector3(0f, 0f, -speedKmh / 3.6f));
        var world = new GameWorld([], [start], [], terrain: new HeightField(-200, -200, 201, 201, heights));

        return (world, world.Vehicles[0]);
    }

    private static Vehicle Drive((GameWorld World, Vehicle Car) scene, VehicleInput input, float seconds)
    {
        scene.Car.Input = input;
        Simulate(scene.World, seconds);

        return scene.Car;
    }

    private static void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
        }
    }

    /// <returns>The angle between the direction of the car and its movement in degrees.</returns>
    private static float GetSlideAngle(in RigidBody body)
    {
        var velocity = Vector3.Transform(body.LinearVelocity, Quaternion.Conjugate(body.Pose.Orientation));
        return MathF.Atan2(velocity.X, -velocity.Z) * DegreesPerRadian;
    }
}
