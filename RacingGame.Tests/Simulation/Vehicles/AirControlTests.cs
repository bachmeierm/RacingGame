using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class AirControlTests
{
    private const int StepsPerSecond = 240;

    // High enough for all tests to end before the landing.
    private const double Height = 40;

    private static readonly VehicleSettings Settings = TestData.CarSettings;

    [TestCase(0f, 40f)]
    [TestCase(-40f, 0f)]
    [TestCase(30f, 120f)]
    [TestCase(0f, 180f)]
    [TestCase(90f, 0f)]
    public void CarLevelsOutWithoutInput(float pitchDegrees, float rollDegrees)
    {
        var (world, car) = CreateFlyingCar(Settings, pitchDegrees, rollDegrees);
        Simulate(world, seconds: 2.5f);

        Assert.That(GetUp(car).Y, Is.GreaterThan(0.98f));
        Assert.That(car.Body.AngularVelocity.Length(), Is.LessThan(0.3f));
    }

    [TestCase(1f, 0f, 1f)]
    [TestCase(0f, 1f, -1f)]
    public void ThrottleAndBrakeTiltTheCarToAFixedAngle(float throttle, float brake, float direction)
    {
        var (world, car) = CreateFlyingCar(Settings);
        car.Input = new VehicleInput(throttle, brake, Steering: 0f);
        Simulate(world, seconds: 1.5f);
        Assert.That(GetPitchDegrees(car) * direction, Is.EqualTo(Settings.AirPitchDegrees).Within(1.5f));

        Simulate(world, seconds: 1f);
        Assert.That(GetPitchDegrees(car) * direction, Is.EqualTo(Settings.AirPitchDegrees).Within(1.5f));
    }

    [TestCase(-1f)]
    [TestCase(1f)]
    public void SteeringTurnsTheCarAndKeepsItLevel(float steering)
    {
        var (world, car) = CreateFlyingCar(Settings);
        car.Input = new VehicleInput(Throttle: 0f, Brake: 0f, steering);
        Simulate(world, seconds: 1f);

        // Forward points to the right after turning right.
        Assert.That(GetForward(car).X * steering, Is.GreaterThan(0.3f));
        Assert.That(GetUp(car).Y, Is.GreaterThan(0.98f));
    }

    [Test]
    public void PathOfTheFlightStaysTheSame()
    {
        var (world, car) = CreateFlyingCar(Settings);
        var (freeWorld, freeCar) = CreateFlyingCar(Settings with { AirControl = 0f });
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 1f);
        Simulate(world, seconds: 2f);
        Simulate(freeWorld, seconds: 2f);

        Assert.That((car.Body.Pose.Position - freeCar.Body.Pose.Position).Length(), Is.LessThan(0.001f));
        Assert.That(GetForward(freeCar).X, Is.Zero, "The control is turned off.");
    }

    [Test]
    public void CarOnItsRoofStaysThere()
    {
        var upsideDown = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
        var (world, car) = CreateCar(Settings, [], new WorldPosition(0, 0.36, 0), upsideDown, Vector3.Zero);
        car.Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 1f);
        Simulate(world, seconds: 5f);

        Assert.That(GetUp(car).Y, Is.LessThan(-0.99f));
        Assert.That(car.Body.AngularVelocity.Length(), Is.LessThan(0.05f));
    }

    [Test]
    public void CarLandsOnItsWheelsAfterAJump(
        [Values(60f, 100f, 160f, 250f)] float speedKmh,
        [Values(10f, 20f)] float rampDegrees,
        [Values(0f, 1f)] float throttle)
    {
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(rampDegrees));
        var center = new WorldPosition(0, 0, -20) + Vector3.Transform(new Vector3(0f, -0.25f, -4f), orientation);
        var ramp = new StaticBox(new Pose(center, orientation), new Vector3(3f, 0.25f, 6f));
        var velocity = new Vector3(0f, 0f, -speedKmh / 3.6f);
        var (world, car) = CreateCar(
            Settings, [ramp], new WorldPosition(0, 0.4975, 0), Quaternion.Identity, velocity);
        car.Input = new VehicleInput(throttle, Brake: 0f, Steering: 0f);
        var highest = 0.0;

        for (var i = 0; i < 8 * StepsPerSecond; i++)
        {
            world.Step();
            highest = Math.Max(highest, car.Body.Pose.Position.Y);
            Assert.That(GetUp(car).Y, Is.GreaterThan(0.7f));
        }

        Assert.That(highest, Is.GreaterThan(1.5), "The car has jumped.");
        Assert.That(car.Body.Pose.Position.Y, Is.EqualTo(0.5).Within(0.1));
        Assert.That(GetUp(car).Y, Is.GreaterThan(0.99f));
    }

    private static Vector3 GetUp(Vehicle car) => Vector3.Transform(Vector3.UnitY, car.Body.Pose.Orientation);

    private static Vector3 GetForward(Vehicle car) => Vector3.Transform(-Vector3.UnitZ, car.Body.Pose.Orientation);

    private static float GetPitchDegrees(Vehicle car) => float.RadiansToDegrees(MathF.Asin(GetForward(car).Y));

    private static (GameWorld World, Vehicle Car) CreateFlyingCar(
        VehicleSettings settings,
        float pitchDegrees = 0f,
        float rollDegrees = 0f)
    {
        var orientation = Quaternion.CreateFromYawPitchRoll(
            yaw: 0f, float.DegreesToRadians(pitchDegrees), float.DegreesToRadians(rollDegrees));

        return CreateCar(
            settings, [], new WorldPosition(0, Height, 0), orientation, velocity: new Vector3(0f, 0f, -30f));
    }

    private static (GameWorld World, Vehicle Car) CreateCar(
        VehicleSettings settings,
        StaticBox[] staticBoxes,
        WorldPosition position,
        Quaternion orientation,
        Vector3 velocity)
    {
        var world = new GameWorld(
            staticBoxes, [new VehicleStart(settings, new Pose(position, orientation), velocity)], []);
        return (world, world.Vehicles[0]);
    }

    private static void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
        }
    }
}
