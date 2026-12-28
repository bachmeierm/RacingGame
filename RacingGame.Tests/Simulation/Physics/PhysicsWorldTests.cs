using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Tests.Simulation.Physics;

public sealed class PhysicsWorldTests
{
    private const int StepsPerSecond = 240;

    private static readonly Vector3 HalfSize = new(0.9f, 0.6f, 2f);

    [Test]
    public void BodyFallsWithGravity()
    {
        var world = new PhysicsWorld([], [CreateBody(new WorldPosition(0, 100, 0), Quaternion.Identity)]);
        Simulate(world, seconds: 2f);

        Assert.That(world.Bodies[0].LinearVelocity.Y, Is.EqualTo(-9.81f * 2f).Within(0.01f));
        Assert.That(world.Bodies[0].Pose.Position.Y, Is.EqualTo(100 - 9.81 * 2).Within(0.05));
    }

    [Test]
    public void TumblingBodyComesToRestOnOneOfItsFaces([Range(0, 19)] int seed)
    {
        // Far away from the origin, where float positions would not be precise enough.
        var random = new Random(seed);
        var body = CreateBody(new WorldPosition(20_000, 5, -20_000), CreateRandomOrientation(random));
        body.AngularVelocity = CreateRandomVector(random) * 5f;

        var world = new PhysicsWorld([], [body]);

        // A body that lands upright rocks for several seconds.
        Simulate(world, seconds: 12f);

        var result = world.Bodies[0];
        var height = (float)result.Pose.Position.Y;
        var distanceToFace = new[] { HalfSize.X, HalfSize.Y, HalfSize.Z }.Min(half => MathF.Abs(half - height));

        AssertIsAtRest(result);
        Assert.That(distanceToFace, Is.LessThan(0.002f));
    }

    [Test]
    public void ImpactDoesNotAddEnergy([Range(0, 19)] int seed)
    {
        // Only a cube keeps its rotational energy in the air, because the simulation ignores the gyroscopic torque.
        const float cubeHalfSize = 0.8f;

        var random = new Random(seed);
        var pose = new Pose(new WorldPosition(0, 8, 0), CreateRandomOrientation(random));
        var body = new RigidBody(pose, new Vector3(cubeHalfSize), mass: 1300f, friction: 0.7f);
        body.LinearVelocity = CreateRandomVector(random) * 20f;
        body.AngularVelocity = CreateRandomVector(random) * 5f;

        var world = new PhysicsWorld([CreateSlope(angle: 20f)], [body]);
        var energy = GetCubeEnergy(body);

        for (var i = 0; i < 4 * StepsPerSecond; i++)
        {
            world.Step();
            var newEnergy = GetCubeEnergy(world.Bodies[0]);

            // Pushing the body out of the ground lifts it a little.
            Assert.That(newEnergy, Is.LessThan(energy + 0.005f));
            energy = newEnergy;
        }
    }

    [TestCase(0.8f, true)]
    [TestCase(0.2f, false)]
    public void FrictionDecidesWhetherABodySlidesDownASlope(float friction, bool holds)
    {
        const float angle = 20f;

        // Resting on the surface, which passes through the origin.
        var slope = CreateSlope(angle);
        var up = Vector3.Transform(Vector3.UnitY, slope.Pose.Orientation);
        var body = CreateBody(
            new WorldPosition(0, 5, 0) + up * HalfSize.Y, slope.Pose.Orientation, friction);

        var world = new PhysicsWorld([slope], [body]);
        Simulate(world, seconds: 1f);
        var start = world.Bodies[0].Pose.Position;
        Simulate(world, seconds: 1f);
        var movement = (world.Bodies[0].Pose.Position - start).Length();

        if (holds)
        {
            Assert.That(movement, Is.LessThan(0.001f));
        }
        else
        {
            // Second one of an accelerated movement: a * (2² - 1²) / 2.
            const float radians = angle * MathF.PI / 180f;
            var acceleration = 9.81f * (MathF.Sin(radians) - friction * MathF.Cos(radians));

            Assert.That(movement, Is.EqualTo(acceleration * 1.5f).Within(2).Percent);
        }
    }

    [Test]
    public void FastBodyDoesNotPassThroughAThinWall(
        [Values(20f, 85f, 150f)] float speed,
        [Values(-0.9f, 0f, 0.4f, 1.5f)] float yaw,
        [Values(0f, 0.7f)] float roll,
        [Range(0f, 0.6f, 0.1f)] float offset)
    {
        var wall = new StaticBox(
            new Pose(new WorldPosition(0, 5, -20), Quaternion.Identity), new Vector3(200f, 5f, 0.1f));
        var body = CreateBody(new WorldPosition(0, 3, offset), Quaternion.CreateFromYawPitchRoll(yaw, 0f, roll));
        body.LinearVelocity = new Vector3(0f, 0f, -speed);

        var world = new PhysicsWorld([wall], [body]);

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            Assert.That(world.Bodies[0].Pose.Position.Z, Is.GreaterThan(-20));
        }
    }

    [Test]
    public void SmallBodyDoesNotSkipAWallWithinOneStep([Range(0f, 0.6f, 0.05f)] float offset)
    {
        // Moves 0.6 m per step, which is more than the wall and the body together.
        var wall = new StaticBox(
            new Pose(new WorldPosition(0, 5, -20), Quaternion.Identity), new Vector3(200f, 5f, 0.1f));
        var pose = new Pose(new WorldPosition(0, 3, offset), Quaternion.Identity);
        var body = new RigidBody(pose, new Vector3(0.1f), mass: 10f, friction: 0.7f)
        {
            LinearVelocity = new Vector3(0f, 0f, -150f)
        };

        var world = new PhysicsWorld([wall], [body]);
        Simulate(world, seconds: 1f);

        Assert.That(world.Bodies[0].Pose.Position.Z, Is.GreaterThan(-20));
    }

    [Test]
    public void BodyInsideTheGroundIsPushedOutWithoutJumping()
    {
        var world = new PhysicsWorld([], [CreateBody(new WorldPosition(0, 0.3, 0), Quaternion.Identity)]);
        var highest = 0.0;

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            highest = Math.Max(highest, world.Bodies[0].Pose.Position.Y);
        }

        AssertIsAtRest(world.Bodies[0]);
        Assert.That(highest, Is.EqualTo(HalfSize.Y).Within(0.002));
    }

    [Test]
    public void CollisionKeepsTheMomentum([Range(0, 9)] int seed)
    {
        // Both bodies meet far above the ground.
        var random = new Random(seed);
        var light = CreateBody(new WorldPosition(0, 500, 0), CreateRandomOrientation(random));
        var heavy = new RigidBody(
            new Pose(new WorldPosition(0.5, 500, -10), CreateRandomOrientation(random)), HalfSize, mass: 2600f, 0.7f);
        light.LinearVelocity = new Vector3(0f, 0f, -30f);

        var world = new PhysicsWorld([], [light, heavy]);
        Simulate(world, seconds: 1f);

        var first = world.Bodies[0];
        var second = world.Bodies[1];
        var momentum = first.LinearVelocity * 1300f + second.LinearVelocity * 2600f;

        Assert.That(second.LinearVelocity.Z, Is.LessThan(-1f), "The bodies must have touched.");
        Assert.That(momentum.X, Is.Zero.Within(5f));
        Assert.That(momentum.Z, Is.EqualTo(-30f * 1300f).Within(5f));
    }

    [Test]
    public void FastBodiesDoNotPassThroughEachOther([Range(0f, 0.6f, 0.05f)] float offset)
    {
        // They approach with 1.25 m per step, more than twice the size of both.
        var halfSize = new Vector3(0.1f);
        var left = new RigidBody(
            new Pose(new WorldPosition(-20 - offset, 100, 0), Quaternion.Identity), halfSize, mass: 10f, 0.7f)
        {
            LinearVelocity = new Vector3(150f, 0f, 0f)
        };
        var right = new RigidBody(new Pose(new WorldPosition(20, 100, 0), Quaternion.Identity), halfSize, 10f, 0.7f)
        {
            LinearVelocity = new Vector3(-150f, 0f, 0f)
        };

        var world = new PhysicsWorld([], [left, right]);
        Simulate(world, seconds: 1f);

        Assert.That(world.Bodies[0].Pose.Position.X, Is.LessThan(world.Bodies[1].Pose.Position.X));
    }

    [Test]
    public void BodyRestsOnAnotherBody()
    {
        var lower = CreateBody(new WorldPosition(0, HalfSize.Y, 0), Quaternion.Identity);
        var upper = CreateBody(new WorldPosition(0.2, HalfSize.Y * 3 + 0.5, 0.3), Quaternion.Identity);

        var world = new PhysicsWorld([], [lower, upper]);
        Simulate(world, seconds: 3f);

        AssertIsAtRest(world.Bodies[1]);
        Assert.That(world.Bodies[1].Pose.Position.Y, Is.EqualTo(HalfSize.Y * 3).Within(0.005));
    }

    [Test]
    public void SameStartGivesTheSameResult()
    {
        var first = CreateBusyWorld();
        var second = CreateBusyWorld();

        Simulate(first, seconds: 5f);
        Simulate(second, seconds: 5f);

        for (var i = 0; i < first.Bodies.Length; i++)
        {
            Assert.That(first.Bodies[i], Is.EqualTo(second.Bodies[i]));
        }
    }

    [Test]
    public void ExtremeSpeedsStayValid([Range(0, 9)] int seed)
    {
        var random = new Random(seed);
        var body = CreateBody(new WorldPosition(0, 0.2, 0), CreateRandomOrientation(random));
        body.LinearVelocity = CreateRandomVector(random) * 1000f;
        body.AngularVelocity = CreateRandomVector(random) * 1000f;

        var world = new PhysicsWorld([CreateSlope(angle: 45f)], [body]);

        for (var i = 0; i < 5 * StepsPerSecond; i++)
        {
            world.Step();

            var result = world.Bodies[0];
            Assert.That(float.IsFinite((float)result.Pose.Position.Y), Is.True);
            Assert.That(result.Pose.Orientation.Length(), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(float.IsFinite(result.LinearVelocity.Length()), Is.True);
        }
    }

    [Test]
    public void StepsDoNotAllocate()
    {
        var world = CreateBusyWorld();
        Simulate(world, seconds: 1f);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Simulate(world, seconds: 2f);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void InterpolationBlendsTheLastTwoSteps()
    {
        var body = CreateBody(new WorldPosition(0, 100, 0), Quaternion.Identity);
        body.LinearVelocity = new Vector3(240f, 0f, 0f);

        var world = new PhysicsWorld([], [body]);
        world.Step();
        world.Step();

        Assert.That(world.GetInterpolatedPose(0, amount: 0.25f).Position.X, Is.EqualTo(1.25).Within(1e-4));

        world.ResetBody(0, body);

        Assert.That(world.GetInterpolatedPose(0, amount: 0.25f), Is.EqualTo(body.Pose));
    }

    /// <summary>Bodies that fall on a slope, against a wall and on the ground.</summary>
    private static PhysicsWorld CreateBusyWorld()
    {
        var random = new Random(1);
        var bodies = new RigidBody[20];

        for (var i = 0; i < bodies.Length; i++)
        {
            bodies[i] = CreateBody(
                new WorldPosition(random.NextDouble() * 20 - 10, 6 + i % 5, random.NextDouble() * 20 - 10),
                CreateRandomOrientation(random));
            bodies[i].LinearVelocity = CreateRandomVector(random) * 10f;
        }

        var wall = new StaticBox(
            new Pose(new WorldPosition(3, 1, 0), Quaternion.Identity), new Vector3(0.25f, 5f, 10f));

        return new PhysicsWorld([CreateSlope(angle: 15f), wall], bodies);
    }

    /// <summary>A large slope whose surface is 5 m above the ground at the origin.</summary>
    private static StaticBox CreateSlope(float angle)
    {
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle * MathF.PI / 180f);
        var halfSize = new Vector3(10f, 1f, 10f);
        var center = new WorldPosition(0, 5, 0) + Vector3.Transform(new Vector3(0f, -halfSize.Y, 0f), orientation);

        return new StaticBox(new Pose(center, orientation), halfSize);
    }

    private static RigidBody CreateBody(WorldPosition position, Quaternion orientation, float friction = 0.7f) =>
        new(new Pose(position, orientation), HalfSize, mass: 1300f, friction);

    private static void Simulate(PhysicsWorld world, float seconds)
    {
        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
        }
    }

    private static void AssertIsAtRest(in RigidBody body)
    {
        Assert.That(body.LinearVelocity.Length(), Is.LessThan(0.002f));
        Assert.That(body.AngularVelocity.Length(), Is.LessThan(0.002f));
    }

    /// <returns>The kinetic and potential energy per kg.</returns>
    private static float GetCubeEnergy(in RigidBody body)
    {
        var inertia = body.HalfSize.X * body.HalfSize.X * 2f / 3f;

        return body.LinearVelocity.LengthSquared() / 2f +
               body.AngularVelocity.LengthSquared() * inertia / 2f +
               9.81f * (float)body.Pose.Position.Y;
    }

    private static Quaternion CreateRandomOrientation(Random random) => Quaternion.Normalize(new Quaternion(
        random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f));

    /// <returns>A vector whose components are between -1 and 1.</returns>
    private static Vector3 CreateRandomVector(Random random) =>
        new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 2f - Vector3.One;
}
