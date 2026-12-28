using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class ChaseCameraTests
{
    private const float QuarterTurn = MathF.PI / 2f;

    private static readonly ChaseCameraSettings Settings = TestData.CameraSettings;
    private static readonly GameWorld EmptyWorld = new([], [], []);

    [Test]
    public void CameraStaysBehindTheHeadingAtLowAndReverseSpeed([Values(0f, 1f, -10f)] float speed)
    {
        var camera = new ChaseCamera(Settings);
        var car = CreatePose(yaw: 0.7f);
        Follow(camera, car, GetForward(car) * speed, seconds: 2f);

        Assert.That(GetAngle(GetForward(camera.Pose), GetForward(car)), Is.LessThan(0.01f));
        Assert.That(Vector3.Dot(camera.Pose.Position - car.Position, GetForward(car)), Is.Negative);
    }

    [TestCase(0.8f, 25f)]
    [TestCase(2.5f, 40f, Description = "Spinning backwards at high speed.")]
    public void CameraFollowsTheMovementInASlide(float slide, float speed)
    {
        var camera = new ChaseCamera(Settings);
        var velocity = GetForward(CreatePose(slide)) * speed;
        Follow(camera, CreatePose(yaw: 0f), velocity, seconds: 2f);

        Assert.That(GetAngle(GetForward(camera.Pose), velocity), Is.LessThan(0.01f));
    }

    [Test]
    public void CameraTurnsTheShortWay()
    {
        // From 170 to 190 degrees.
        var camera = new ChaseCamera(Settings);
        Follow(camera, CreatePose(17f / 9f * QuarterTurn), Vector3.Zero, seconds: 1f);
        var end = CreatePose(19f / 9f * QuarterTurn);

        for (var i = 0; i < 100; i++)
        {
            camera.Update(EmptyWorld, end, Vector3.Zero, isBoosting: false, Vector2.Zero, deltaTime: 0.01f);
            Assert.That(GetAngle(GetForward(camera.Pose), GetForward(end)), Is.LessThan(0.36f));
        }
    }

    [Test]
    public void DistanceAndFieldOfViewGrowWithTheSpeed()
    {
        var car = CreatePose(yaw: 0f);
        var standing = new ChaseCamera(Settings);
        var fast = new ChaseCamera(Settings);
        Follow(standing, car, Vector3.Zero, seconds: 1f);
        Follow(fast, car, GetForward(car) * 60f, seconds: 1f);

        Assert.That(fast.FieldOfView, Is.GreaterThan(standing.FieldOfView));
        Assert.That(
            (fast.Pose.Position - car.Position).Length(),
            Is.GreaterThan((standing.Pose.Position - car.Position).Length()));
    }

    [Test]
    public void FrameRateDoesNotChangeTheMovement()
    {
        var slow = TurnFor(framesPerSecond: 30);
        var fast = TurnFor(framesPerSecond: 240);

        Assert.That((slow.Position - fast.Position).Length(), Is.LessThan(0.001f));

        static Pose TurnFor(int framesPerSecond)
        {
            var camera = new ChaseCamera(Settings);
            Follow(camera, CreatePose(yaw: 0f), Vector3.Zero, seconds: 0.1f);
            var car = CreatePose(yaw: 1f);

            for (var i = 0; i < framesPerSecond / 5; i++)
            {
                camera.Update(EmptyWorld, car, GetForward(car) * 30f, isBoosting: false, Vector2.One, 1f / framesPerSecond);
            }

            return camera.Pose;
        }
    }

    [Test]
    public void StickLooksAroundAndReturns()
    {
        var camera = new ChaseCamera(Settings);
        var car = CreatePose(yaw: 0f);

        Follow(camera, car, Vector3.Zero, seconds: 2f, new Vector2(0.5f, 0f));
        Assert.That(GetForward(camera.Pose).X, Is.GreaterThan(0.9f), "Half of the range looks to the right.");

        Follow(camera, car, Vector3.Zero, seconds: 2f);
        Assert.That(GetAngle(GetForward(camera.Pose), GetForward(car)), Is.LessThan(0.01f));
    }

    [Test]
    public void CameraStaysAboveTheGround([Values(-1f, 1f)] float lookUp, [Values(0f, 70f)] float speed)
    {
        var camera = new ChaseCamera(Settings);
        var car = CreatePose(yaw: 0f);
        Follow(camera, car, GetForward(car) * speed, seconds: 2f, new Vector2(0f, lookUp));

        Assert.That(camera.Pose.Position.Y, Is.GreaterThan(0.3));
    }

    [Test]
    public void CarDoesNotJitterWithIrregularFrameTimes()
    {
        var pose = new Pose(new WorldPosition(0, 0.4975, 0), Quaternion.Identity);
        var start = new VehicleStart(TestData.CarSettings, pose, new Vector3(0f, 0f, -55f));
        var world = new GameWorld([], [start], props: []);
        var car = world.Vehicles[0];
        car.Input = new VehicleInput(Throttle: 0.7f, Brake: 0f, Steering: 0.3f);

        var camera = new ChaseCamera(Settings);
        var time = new FixedTimeStep(PhysicsWorld.TimeStep);
        var random = new Random(1);
        var lastPosition = default(Vector3);
        var lastMovement = Vector3.Zero;

        for (var i = 0; i < 1000; i++)
        {
            var deltaTime = 0.004f + random.NextSingle() * 0.01f;

            for (var steps = time.Advance(deltaTime); steps > 0; steps--)
            {
                world.Step();
            }

            var drawn = car.GetInterpolatedPose(time.InterpolationAmount);
            camera.Update(EmptyWorld, drawn, car.Body.LinearVelocity, isBoosting: false, Vector2.Zero, deltaTime);

            // Compares the speed of the car on the screen between two frames.
            var position = Vector3.Transform(
                drawn.Position - camera.Pose.Position, Quaternion.Conjugate(camera.Pose.Orientation));
            var movement = (position - lastPosition) / deltaTime;

            if (i > 300)
            {
                Assert.That((movement - lastMovement).Length() * deltaTime, Is.LessThan(0.001f));
            }

            lastPosition = position;
            lastMovement = movement;
        }
    }

    private static Pose CreatePose(float yaw) =>
        new(new WorldPosition(1000, 0.5, -2000), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));

    [Test]
    public void BoostWidensTheViewAndMovesTheCameraBack()
    {
        var car = new Pose(default, Quaternion.Identity);
        var velocity = GetForward(car) * 60f;
        var normal = new ChaseCamera(TestData.CameraSettings);
        var boosting = new ChaseCamera(TestData.CameraSettings);

        for (var i = 0; i < 300; i++)
        {
            normal.Update(EmptyWorld, car, velocity, isBoosting: false, Vector2.Zero, 0.01f);
            boosting.Update(EmptyWorld, car, velocity, isBoosting: i > 0, Vector2.Zero, 0.01f);
        }

        Assert.That(boosting.FieldOfView, Is.GreaterThan(normal.FieldOfView + 0.1f));
        Assert.That(boosting.Pose.Position.Z, Is.GreaterThan(normal.Pose.Position.Z + 0.5));
    }

    [Test]
    public void AFallingVehicleStaysInThePicture()
    {
        const float fallSpeed = 50f;
        const float deltaTime = 0.01f;
        var camera = new ChaseCamera(TestData.CameraSettings);
        var velocity = new Vector3(0f, -fallSpeed, -10f);
        var car = new Pose(default, Quaternion.Identity);

        for (var i = 0; i < 300; i++)
        {
            car = car with { Position = car.Position + velocity * deltaTime };
            camera.Update(EmptyWorld, car, velocity, isBoosting: false, Vector2.Zero, deltaTime);

            var toCar = Vector3.Transform(
                car.Position - camera.Pose.Position, Quaternion.Conjugate(camera.Pose.Orientation));
            Assert.That(MathF.Atan2(MathF.Abs(toCar.Y), -toCar.Z), Is.LessThan(camera.FieldOfView / 2f * 0.8f));
        }
    }

    [Test]
    public void TheCameraStaysInFrontOfAWallAndMovesBackAfterwards()
    {
        const float wallDistance = 3f;
        const float deltaTime = 0.01f;
        var wall = new StaticBox(
            new Pose(new WorldPosition(0, 5, wallDistance + 1), Quaternion.Identity), new Vector3(20f, 5f, 1f));
        var world = new GameWorld([wall], [], []);
        var car = new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity);
        var camera = new ChaseCamera(TestData.CameraSettings);

        camera.Update(world, car, Vector3.Zero, isBoosting: false, Vector2.Zero, deltaTime);
        Assert.That(camera.Pose.Position.Z, Is.InRange(wallDistance - 0.6f, wallDistance - 0.2f));

        var before = camera.Pose.Position.Z;

        for (var i = 0; i < 200; i++)
        {
            camera.Update(EmptyWorld, car, Vector3.Zero, isBoosting: false, Vector2.Zero, deltaTime);
            Assert.That(camera.Pose.Position.Z - before, Is.InRange(-0.001, 0.07));
            before = camera.Pose.Position.Z;
        }

        Assert.That(before, Is.GreaterThan(TestData.CameraSettings.Distance * 0.95f));
    }

    private static Vector3 GetForward(in Pose pose)
    {
        var forward = Vector3.Transform(-Vector3.UnitZ, pose.Orientation);
        return Vector3.Normalize(forward with { Y = 0f });
    }

    private static float GetAngle(Vector3 first, Vector3 second) =>
        MathF.Acos(Math.Clamp(Vector3.Dot(first, Vector3.Normalize(second)), -1f, 1f));

    private static void Follow(ChaseCamera camera, in Pose car, Vector3 velocity, float seconds, Vector2 look = default)
    {
        const float deltaTime = 0.01f;

        for (var i = 0; i < seconds / deltaTime; i++)
        {
            camera.Update(EmptyWorld, car, velocity, isBoosting: false, look, deltaTime);
        }
    }
}
