using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Physics;

public sealed class TriangleMeshTests
{
    private const int StepsPerSecond = 240;
    private const float Gravity = 9.81f;

    private static readonly Vector3 CarHalfSize = new(0.9f, 0.35f, 2.1f);

    // Far away from the origin and off the grid, where rounding errors would show.
    private static readonly WorldPosition Center = new(3012.3, 50, -2507.7);

    [Test]
    public void BodySlidesOverAFlatMeshLikeOverASingleBox(
        [Range(0, 19)] int seed,
        [Values(2f, 15f, 60f)] float speed)
    {
        const float friction = 0.4f;

        var random = new Random(seed);
        var mesh = CreateFlatMesh(Quaternion.Identity, random);
        var yaw = random.NextSingle() * MathF.Tau;
        var body = CreateCar(
            Center + new Vector3(0f, CarHalfSize.Y, 0f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), friction);
        var direction = random.NextSingle() * MathF.Tau;
        body.LinearVelocity = new Vector3(MathF.Cos(direction), 0f, MathF.Sin(direction)) * speed;

        var meshWorld = new PhysicsWorld([], [body], [mesh]);
        var boxWorld = new PhysicsWorld([CreateFlatBox()], [body]);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            var before = meshWorld.Bodies[0].LinearVelocity;
            meshWorld.Step();
            boxWorld.Step();
            var change = (meshWorld.Bodies[0].LinearVelocity - before).Length();

            // Friction is the only force. Getting caught on an edge would stop the body much harder.
            Assert.That(change, Is.LessThan(friction * Gravity / StepsPerSecond * 1.5f + 0.001f));
        }

        var difference = meshWorld.Bodies[0].Pose.Position - boxWorld.Bodies[0].Pose.Position;
        Assert.That(difference.Length(), Is.LessThan(0.15f));
        Assert.That(meshWorld.Bodies[0].AngularVelocity.Length(), Is.LessThan(0.1f));
    }

    [Test]
    public void BodyScrapesAlongAMeshWallWithoutGettingCaught(
        [Range(0, 9)] int seed,
        [Values(10f, 40f, 83f)] float speed,
        [Values(0.1f, 0.3f)] float approach)
    {
        // The wall faces +X. Far above the ground, so that only the wall can touch the body.
        var random = new Random(seed);
        var mesh = CreateFlatMesh(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f), random);
        var body = CreateCar(
            Center + new Vector3(CarHalfSize.X + 0.6f, 30f, 60f),
            Quaternion.CreateFromYawPitchRoll(random.NextSingle() * 0.2f, random.NextSingle() * 0.1f, 0f),
            friction: 0f);
        body.LinearVelocity = new Vector3(-speed * approach, 0f, -speed);

        var world = new PhysicsWorld([], [body], [mesh]);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();

            // Without friction, nothing can slow the movement along the wall.
            Assert.That(world.Bodies[0].LinearVelocity.Z, Is.EqualTo(-speed).Within(0.01f + speed * 0.0001f));
            Assert.That(world.Bodies[0].Pose.Position.X, Is.GreaterThan(Center.X + 0.3));
        }

        Assert.That(world.Bodies[0].LinearVelocity.X, Is.GreaterThan(-speed * approach / 2f), "The wall was not hit.");
    }

    [Test]
    public void BodySlidesSmoothlyOverGentleHills([Range(0, 19)] int seed, [Values(10f, 30f)] float speed)
    {
        var random = new Random(seed);
        var mesh = TestMeshes.CreateGrid(
            Center, Quaternion.Identity, 200f, 100, (x, z) => MathF.Sin(x * 0.1f) + MathF.Sin(z * 0.13f), random);
        var direction = random.NextSingle() * MathF.Tau;
        var body = CreateCar(
            Center + new Vector3(0f, 1f, 0f),
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, random.NextSingle() * MathF.Tau),
            friction: 0f);
        body.LinearVelocity = new Vector3(MathF.Cos(direction), 0f, MathF.Sin(direction)) * speed;

        var world = new PhysicsWorld([], [body], [mesh]);
        Simulate(world, seconds: 0.5f);

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            var before = GetHorizontalSpeed(world.Bodies[0]);
            world.Step();

            // Slopes and landings change the speed a little, getting caught would cost most of it.
            Assert.That(GetHorizontalSpeed(world.Bodies[0]), Is.EqualTo(before).Within(speed * 0.06f));
        }

        Assert.That(GetHorizontalSpeed(world.Bodies[0]), Is.GreaterThan(speed * 0.5f));
    }

    [Test]
    public void TumblingBodyComesToRestOnAMesh([Range(0, 19)] int seed)
    {
        var random = new Random(seed);
        var body = CreateCar(Center + new Vector3(0f, 4f, 0f), CreateRandomOrientation(random), friction: 0.7f);
        var world = new PhysicsWorld([], [body], [CreateFlatMesh(Quaternion.Identity, random)]);

        // A body that lands upright rocks for a long time.
        Simulate(world, seconds: 16f);

        var result = world.Bodies[0];
        var height = (float)(result.Pose.Position.Y - Center.Y);

        Assert.That(result.LinearVelocity.Length(), Is.LessThan(0.002f));
        Assert.That(result.AngularVelocity.Length(), Is.LessThan(0.002f));
        Assert.That(
            new[] { CarHalfSize.X, CarHalfSize.Y, CarHalfSize.Z }.Min(half => MathF.Abs(half - height)),
            Is.LessThan(0.002f));
    }

    [Test]
    public void FastBodyDoesNotPassThroughAMesh(
        [Range(0, 9)] int seed,
        [Values(20f, 83f, 150f)] float speed,
        [Values(0.1f, 0.5f, 1f)] float steepness)
    {
        var random = new Random(seed);
        var body = CreateCar(Center + new Vector3(0f, 8f, 0f), CreateRandomOrientation(random), friction: 0.4f);
        var direction = random.NextSingle() * MathF.Tau;
        var horizontal = MathF.Sqrt(1f - steepness * steepness);
        body.LinearVelocity = new Vector3(
            MathF.Cos(direction) * horizontal, -steepness, MathF.Sin(direction) * horizontal) * speed;

        // Hilly, so that the body also hits triangles ahead of it.
        var mesh = TestMeshes.CreateGrid(
            Center, Quaternion.Identity, 400f, 100, (x, z) => 2f * MathF.Sin(x * 0.1f) * MathF.Sin(z * 0.1f), random);
        var world = new PhysicsWorld([], [body], [mesh]);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
            var position = world.Bodies[0].Pose.Position;
            var isAbove = world.TryCastRay(position, -Vector3.UnitY, 500f, out var hit) &&
                          position.Y - hit.Distance > Center.Y - 3;
            Assert.That(isAbove, "The body is below the mesh.");
        }
    }

    [Test]
    public void ThinMeshWallStopsBodiesFromBothSides(
        [Values(-1f, 1f)] float side,
        [Values(5f, 40f, 83f)] float speed,
        [Values(0f, 0.4f, 1.2f)] float yaw)
    {
        var wall = TestMeshes.CreateBox(Center, new Vector3(100f, 2f, 0.1f));
        var body = CreateCar(
            Center + new Vector3(0f, 0f, 6f * side), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), 0.4f);
        body.LinearVelocity = new Vector3(speed * 0.3f, 0f, -speed * side);
        var world = new PhysicsWorld([], [body], [wall]);

        for (var i = 0; i < StepsPerSecond / 2; i++)
        {
            world.Step();
            Assert.That((world.Bodies[0].Pose.Position.Z - Center.Z) * side, Is.GreaterThan(0.9));
        }
    }

    [Test]
    public void FastBodyPassesCloseToAnObstacleWithoutTouchingIt(
        [Values(false, true)] bool isMesh,
        [Values(0.02f, 0.05f, 0.15f)] float distance,
        [Values(-3f, 0f, 2f)] float yawDegrees,
        [Values(0f, 4f)] float rollDegrees,
        [Values(30f, 60f, 83f)] float speed)
    {
        const float degrees = MathF.PI / 180f;

        var orientation = Quaternion.CreateFromYawPitchRoll(yawDegrees * degrees, 0f, rollDegrees * degrees);
        var reach = CarHalfSize.X * MathF.Abs(Vector3.Transform(Vector3.UnitX, orientation).X) +
                    CarHalfSize.Y * MathF.Abs(Vector3.Transform(Vector3.UnitY, orientation).X) +
                    CarHalfSize.Z * MathF.Abs(Vector3.Transform(Vector3.UnitZ, orientation).X);
        var body = CreateCar(Center + new Vector3(-1f - reach - distance, 0f, 10f), orientation, friction: 0.4f);
        body.LinearVelocity = new Vector3(0f, 0f, -speed);

        var halfSize = new Vector3(1f, 5f, 2f);
        var world = isMesh
            ? new PhysicsWorld([], [body], [TestMeshes.CreateBox(Center, halfSize)])
            : new PhysicsWorld([new StaticBox(new Pose(Center, Quaternion.Identity), halfSize)], [body]);
        Simulate(world, seconds: 20f / speed);

        Assert.That(world.Bodies[0].Pose.Position.Z, Is.LessThan(Center.Z - 5));
        Assert.That(world.Bodies[0].LinearVelocity.X, Is.Zero);
        Assert.That(world.Bodies[0].LinearVelocity.Z, Is.EqualTo(-speed));
        Assert.That(world.Bodies[0].AngularVelocity, Is.EqualTo(Vector3.Zero));
    }

    [Test]
    public void BodyBehindASurfaceIsNotTouched()
    {
        var body = CreateCar(Center + new Vector3(0f, -0.2f, 0f), Quaternion.Identity, friction: 0.4f);
        var world = new PhysicsWorld([], [body], [CreateFlatMesh(Quaternion.Identity, new Random(1))]);
        Simulate(world, seconds: 0.5f);

        Assert.That(world.Bodies[0].LinearVelocity.Y, Is.EqualTo(-Gravity * 0.5f).Within(0.01f));
        Assert.That(world.Bodies[0].AngularVelocity.Length(), Is.Zero);
    }

    [Test]
    public void BodyRestsAcrossTheTopOfAThinWall()
    {
        var wall = TestMeshes.CreateBox(Center, new Vector3(5f, 2f, 0.1f));
        var body = CreateCar(Center + new Vector3(0f, 2.4f, 0.03f), Quaternion.Identity, friction: 0.7f);
        var world = new PhysicsWorld([], [body], [wall]);
        Simulate(world, seconds: 0.3f);

        Assert.That(world.Bodies[0].Pose.Position.Y - Center.Y, Is.EqualTo(2.35).Within(0.03));
        Assert.That(MathF.Abs(world.Bodies[0].LinearVelocity.X), Is.LessThan(0.01f));
    }

    [Test]
    public void VehicleDrivesOnAMeshLikeOnABox([Values(-1f, 0f, 0.3f)] float steering)
    {
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(Center + new Vector3(0f, 0.4975f, 90f), Quaternion.Identity),
            new Vector3(0f, 0f, -25f));
        var meshWorld = new GameWorld([], [start], [], [CreateFlatMesh(Quaternion.Identity, new Random(1))]);
        var boxWorld = new GameWorld([CreateFlatBox()], [start], []);
        meshWorld.Vehicles[0].Input = new VehicleInput(Throttle: 1f, Brake: 0f, steering);
        boxWorld.Vehicles[0].Input = meshWorld.Vehicles[0].Input;

        for (var i = 0; i < 3 * StepsPerSecond; i++)
        {
            meshWorld.Step();
            boxWorld.Step();
        }

        var difference = meshWorld.Vehicles[0].Body.Pose.Position - boxWorld.Vehicles[0].Body.Pose.Position;
        Assert.That(difference.Length(), Is.LessThan(0.05f));
    }

    [Test]
    public void VehicleStaysAboveTheHills([Values(30f, 100f, 300f)] float speedKmh, [Values(0f, 180f)] float roll)
    {
        var hills = new TestHills(Center);
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * MathF.PI / 180f);
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(Center + new Vector3(3f, 3.5f, 40f), orientation),
            new Vector3(0f, 0f, -speedKmh / 3.6f));
        var world = new GameWorld([], [start], [], [hills.CreateCollision()]);
        world.Vehicles[0].Input = new VehicleInput(Throttle: 0.3f, Brake: 0f, Steering: 0f);

        for (var i = 0; i < 5 * StepsPerSecond && world.Vehicles[0].Body.Pose.Position.Z > Center.Z - 40; i++)
        {
            world.Step();

            var position = world.Vehicles[0].Body.Pose.Position;
            var place = new Vector2((float)(position.X - Center.X), (float)(position.Z - Center.Z));
            var surface = hills.Mesh.Vertices.MinBy(
                vertex => Vector2.DistanceSquared(new Vector2(vertex.Position.X, vertex.Position.Z), place));

            Assert.That(position.Y - Center.Y, Is.GreaterThan(surface.Position.Y));
        }
    }

    [Test]
    public void RaysFindTheSurfaceWithoutGaps()
    {
        var random = new Random(1);
        var mesh = CreateFlatMesh(Quaternion.Identity, random);
        var world = new PhysicsWorld([], [], [mesh]);

        for (var i = 0; i < 100_000; i++)
        {
            var place = new Vector3(random.NextSingle() - 0.5f, 0f, random.NextSingle() - 0.5f) * 190f;
            var hasHit = world.TryCastRay(
                Center + place + new Vector3(0f, 0.5f, 0f), -Vector3.UnitY, maxDistance: 1f, out var hit);

            Assert.That(hasHit);
            Assert.That(hit.Distance, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(hit.Normal.Y, Is.EqualTo(1f).Within(0.0001f));
        }
    }

    [Test]
    public void RaysOnlyHitTheFront()
    {
        var world = new PhysicsWorld([], [], [CreateFlatMesh(Quaternion.Identity, new Random(1))]);

        Assert.That(world.TryCastRay(Center + new Vector3(0f, -1f, 0f), Vector3.UnitY, 5f, out _), Is.False);
        Assert.That(world.TryCastRay(Center + new Vector3(0f, 1f, 0f), -Vector3.UnitY, 0.9f, out _), Is.False);
    }

    [Test]
    public void StepsWithMeshesDoNotAllocate()
    {
        var random = new Random(1);
        var bodies = new RigidBody[10];

        for (var i = 0; i < bodies.Length; i++)
        {
            bodies[i] = CreateCar(
                Center + new Vector3(i * 5f - 25f, 3f, 0f), CreateRandomOrientation(random), friction: 0.4f);
        }

        var world = new PhysicsWorld([], bodies, [CreateFlatMesh(Quaternion.Identity, random)]);
        Simulate(world, seconds: 1f);

        var before = Allocations.StartMeasuring();
        Simulate(world, seconds: 2f);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void InvalidMeshesAreRejected()
    {
        Vector3[] vertices = [Vector3.Zero, Vector3.UnitZ, Vector3.UnitX, new(1f, 0f, 1f)];

        Assert.That(() => new TriangleMesh(default, vertices, [0, 1]), Throws.ArgumentException);
        Assert.That(() => new TriangleMesh(default, vertices, [0, 1, 1]), Throws.ArgumentException);
        Assert.That(
            () => new TriangleMesh(default, vertices, [0, 1, 2, 1, 2, 3]),
            Throws.ArgumentException.With.Message.Contains("opposite"));
        Assert.That(() => new TriangleMesh(default, vertices, [0, 1, 2, 2, 1, 3]), Throws.Nothing);
    }

    private static TriangleMesh CreateFlatMesh(Quaternion orientation, Random random) =>
        TestMeshes.CreateGrid(Center, orientation, size: 200f, cells: 130, (_, _) => 0f, random);

    /// <summary>Creates a box with the same surface as the flat mesh.</summary>
    private static StaticBox CreateFlatBox() => new(
        new Pose(Center + new Vector3(0f, -1f, 0f), Quaternion.Identity), new Vector3(100f, 1f, 100f));

    private static RigidBody CreateCar(WorldPosition position, Quaternion orientation, float friction) =>
        new(new Pose(position, orientation), CarHalfSize, mass: 1300f, friction);

    private static float GetHorizontalSpeed(in RigidBody body) =>
        new Vector2(body.LinearVelocity.X, body.LinearVelocity.Z).Length();

    private static Quaternion CreateRandomOrientation(Random random) => Quaternion.Normalize(new Quaternion(
        random.NextSingle() - 0.5f,
        random.NextSingle() - 0.5f,
        random.NextSingle() - 0.5f,
        random.NextSingle() - 0.5f));

    private static void Simulate(PhysicsWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
        }
    }
}
