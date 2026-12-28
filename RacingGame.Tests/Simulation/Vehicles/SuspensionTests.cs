using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Vehicles;

public sealed class SuspensionTests
{
    private const int StepsPerSecond = 240;

    private static readonly VehicleSettings Settings = TestData.CarSettings;

    /// <summary>The compression of a spring that carries a quarter of the weight.</summary>
    private static readonly float RestCompression =
        Settings.Mass * 9.81f / Vehicle.WheelCount / Settings.SpringStiffness;

    /// <summary>The height of the center of mass while the vehicle stands on level ground.</summary>
    private static readonly float RestHeight =
        Settings.WheelRadius + Settings.SuspensionLength - RestCompression - Settings.SuspensionMountHeight;

    [Test]
    public void VehicleComesToRestAfterAFallFromOneMeter()
    {
        var world = CreateWorld([], new WorldPosition(20_000, RestHeight + 1f, -20_000));
        Simulate(world, seconds: 3f);

        var vehicle = world.Vehicles[0];

        AssertStands(vehicle);

        for (var i = 0; i < Vehicle.WheelCount; i++)
        {
            Assert.That(vehicle.GetCompression(i), Is.EqualTo(RestCompression).Within(1).Percent);
        }
    }

    [Test]
    public void LevelFallLoadsAllWheelsEqually()
    {
        var world = CreateWorld([], new WorldPosition(0, RestHeight + 0.5f, 0));
        var vehicle = world.Vehicles[0];

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();

            for (var wheel = 1; wheel < Vehicle.WheelCount; wheel++)
            {
                Assert.That(vehicle.GetCompression(wheel), Is.EqualTo(vehicle.GetCompression(0)).Within(1e-5f));
            }
        }
    }

    [Test]
    public void StandingVehicleDoesNotMove()
    {
        var world = CreateWorld([], new WorldPosition(0, RestHeight, 0));
        Simulate(world, seconds: 1f);

        var start = world.Vehicles[0].Body.Pose.Position;
        Simulate(world, seconds: 10f);

        Assert.That((world.Vehicles[0].Body.Pose.Position - start).Length(), Is.LessThan(0.0001f));
    }

    [Test]
    public void WheelsStayOnTheGroundWhileTheBodyMoves()
    {
        var world = CreateWorld([], new WorldPosition(0, RestHeight + 0.05f, 0));

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();

            var wheel = world.Vehicles[0].GetInterpolatedWheelPose(0, amount: 1f);
            var isInTheAir = world.Vehicles[0].GetCompression(0) == 0f;

            Assert.That(wheel.Position.Y, isInTheAir
                ? Is.GreaterThanOrEqualTo(Settings.WheelRadius)
                : Is.EqualTo(Settings.WheelRadius).Within(1e-4));
        }
    }

    [Test]
    public void SuspensionAbsorbsABump()
    {
        // A bump of 10 cm across both wheel tracks, made of two flat ramps.
        const float angle = 5f * MathF.PI / 180f;
        const float bumpHeight = 0.1f;
        var halfSize = new Vector3(3f, 0.5f, bumpHeight / MathF.Sin(angle) / 2f);

        var world = CreateWorld(
            [CreateBumpSide(halfSize, angle), CreateBumpSide(halfSize, -angle)],
            new WorldPosition(0, RestHeight, 10),
            new Vector3(0f, 0f, -15f));

        var highest = 0f;

        for (var i = 0; i < 4 * StepsPerSecond; i++)
        {
            world.Step();
            highest = MathF.Max(highest, (float)world.Vehicles[0].Body.Pose.Position.Y);
        }

        var vehicle = world.Vehicles[0];

        AssertStands(vehicle, ignoresForwardMovement: true);
        Assert.That(vehicle.Body.Pose.Position.Z, Is.LessThan(-20), "The vehicle must have passed the bump.");
        Assert.That(highest - RestHeight, Is.InRange(0.01f, bumpHeight));
    }

    [Test]
    public void RollingVehicleStaysValidWithExtremeStarts([Range(0, 19)] int seed)
    {
        var random = new Random(seed);
        var angles = CreateRandomVector(random) * MathF.PI;
        var pose = new Pose(
            new WorldPosition(0, random.NextDouble() * 2, 0),
            Quaternion.CreateFromYawPitchRoll(angles.X, angles.Y, angles.Z));
        var velocity = CreateRandomVector(random) * 200f;
        var wall = new StaticBox(
            new Pose(new WorldPosition(0, 1, -10), Quaternion.Identity), new Vector3(50f, 1f, 0.5f));

        var world = new GameWorld([wall], [new VehicleStart(Settings, pose, velocity)], props: []);

        for (var i = 0; i < 10 * StepsPerSecond; i++)
        {
            world.Step();

            var body = world.Vehicles[0].Body;
            Assert.That(float.IsFinite(body.LinearVelocity.Length() + body.AngularVelocity.Length()), Is.True);
            Assert.That(body.LinearVelocity.Length(), Is.LessThan(500f));
        }
    }

    [Test]
    public void CarDrivesOverTheBumpsAndJumpsOverTheRamp()
    {
        var scene = new TestScene(TestData.CarSettings);
        var world = scene.World;
        var car = scene.Player;
        car.Input = new VehicleInput(Throttle: 0.4f, Brake: 0f, Steering: 0f);
        var highest = 0.0;

        for (var i = 0; i < 9 * StepsPerSecond; i++)
        {
            world.Step();
            highest = Math.Max(highest, car.Body.Pose.Position.Y);
        }

        Assert.That(car.Body.Pose.Position.Z, Is.LessThan(-60));
        Assert.That(highest, Is.GreaterThan(2));
        AssertStands(car, ignoresForwardMovement: true);
    }

    [Test]
    public void SameStartGivesTheSameResult()
    {
        var first = new TestScene(TestData.CarSettings).World;
        var second = new TestScene(TestData.CarSettings).World;

        Simulate(first, seconds: 6f);
        Simulate(second, seconds: 6f);

        for (var i = 0; i < first.Vehicles.Length; i++)
        {
            Assert.That(first.Vehicles[i].Body, Is.EqualTo(second.Vehicles[i].Body));
        }
    }

    [Test]
    public void StepsDoNotAllocate()
    {
        var world = new TestScene(TestData.CarSettings).World;
        Simulate(world, seconds: 1f);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Simulate(world, seconds: 5f);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(allocated, Is.Zero);
    }

    /// <returns>A vector whose components are between -1 and 1.</returns>
    private static Vector3 CreateRandomVector(Random random) =>
        new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 2f - Vector3.One;

    private static GameWorld CreateWorld(
        ReadOnlySpan<StaticBox> staticBoxes,
        WorldPosition position,
        Vector3 velocity = default) =>
        new(staticBoxes, [new VehicleStart(Settings, new Pose(position, Quaternion.Identity), velocity)], props: []);

    /// <summary>Creates one side of a bump whose top is at z = 0.</summary>
    private static StaticBox CreateBumpSide(Vector3 halfSize, float angle)
    {
        // Moves the upper edge of the box to the top of the bump.
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle);
        var upperEdge = new Vector3(0f, halfSize.Y, -MathF.Sign(angle) * halfSize.Z);
        var top = new WorldPosition(0, 2f * halfSize.Z * MathF.Abs(MathF.Sin(angle)), 0);

        return new StaticBox(new Pose(top + -Vector3.Transform(upperEdge, orientation), orientation), halfSize);
    }

    private static void Simulate(GameWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
        }
    }

    private static void AssertStands(Vehicle vehicle, bool ignoresForwardMovement = false)
    {
        var body = vehicle.Body;
        var velocity = body.LinearVelocity;

        if (ignoresForwardMovement)
        {
            velocity.Z = 0f;
        }

        Assert.That(body.Pose.Position.Y, Is.EqualTo(RestHeight).Within(0.002));
        Assert.That(velocity.Length(), Is.LessThan(0.01f));
        Assert.That(body.AngularVelocity.Length(), Is.LessThan(0.01f));
        Assert.That(Vector3.Transform(Vector3.UnitY, body.Pose.Orientation).Y, Is.GreaterThan(0.9999f));
    }
}
