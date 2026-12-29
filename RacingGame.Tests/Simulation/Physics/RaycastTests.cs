using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Tests.Simulation.Physics;

public sealed class RaycastTests
{
    // Two boxes above each other, the upper one with its top at a height of 3 m.
    private readonly PhysicsWorld world = new(
        [
            new StaticBox(new Pose(new WorldPosition(0, 1, 0), Quaternion.Identity), new Vector3(1f, 0.5f, 1f)),
            new StaticBox(new Pose(new WorldPosition(0, 2.5, 0), Quaternion.Identity), new Vector3(1f, 0.5f, 1f))
        ],
        []);

    [Test]
    public void ClosestSurfaceIsHit()
    {
        var hasHit = world.TryCastRay(new WorldPosition(0.5, 5, 0), -Vector3.UnitY, maxDistance: 10f, out var hit);

        Assert.That(hasHit, Is.True);
        Assert.That(hit.Distance, Is.EqualTo(2f).Within(1e-5f));
        Assert.That(hit.Normal, Is.EqualTo(Vector3.UnitY));
    }

    [Test]
    public void GroundIsHitNextToTheBoxes()
    {
        var direction = Vector3.Normalize(new Vector3(3f, -4f, 0f));
        var hasHit = world.TryCastRay(new WorldPosition(2, 4, 0), direction, maxDistance: 10f, out var hit);

        Assert.That(hasHit, Is.True);
        Assert.That(hit.Distance, Is.EqualTo(5f).Within(1e-5f));
        Assert.That(hit.Normal, Is.EqualTo(Vector3.UnitY));
    }

    [TestCase(0f, 1f, 0f, 10f, TestName = "RayMissesAboveEverything")]
    [TestCase(0f, -1f, 0f, 1.9f, TestName = "RayEndsBeforeTheSurface")]
    public void NothingIsHit(float x, float y, float z, float maxDistance)
    {
        Assert.That(world.TryCastRay(new WorldPosition(0, 5, 0), new Vector3(x, y, z), maxDistance, out _), Is.False);
    }

    [Test]
    public void ALongRayHitsTheFirstOfTwoWalls(
        [Values(0.5f, 15.999f, 16f, 16.001f, 47.99f, 48f, 130.3f, 299f)] float distance,
        [Values(0f, 0.2f, 0.7853982f)] float yaw)
    {
        var origin = new WorldPosition(-1234.567, 20, 2345.678);
        var direction = Vector3.Transform(-Vector3.UnitZ, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
        var walls = new PhysicsWorld([], [], [CreateWall(distance), CreateWall(distance + 0.5f)]);

        Assert.That(walls.TryCastRay(origin, direction, maxDistance: 300f, out var hit));
        Assert.That(hit.Distance, Is.EqualTo(distance).Within(1e-3f));
        Assert.That(walls.TryCastRay(origin, direction, distance - 0.1f, out _), Is.False);

        TriangleMesh CreateWall(float wallDistance)
        {
            var right = Vector3.Cross(direction, Vector3.UnitY) * 3f;
            var up = Vector3.UnitY * 3f;

            return new TriangleMesh(
                origin + direction * wallDistance,
                [-right - up, right - up, right + up, up - right],
                [0, 1, 2, 0, 2, 3]);
        }
    }

    [Test]
    public void NormalFollowsTheOrientationOfTheBox()
    {
        const float angle = 0.3f;
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle);
        var slope = new StaticBox(new Pose(new WorldPosition(0, 5, 0), orientation), new Vector3(5f, 1f, 5f));
        var slopeWorld = new PhysicsWorld([slope], []);

        var hasHit = slopeWorld.TryCastRay(new WorldPosition(0, 10, 0), -Vector3.UnitY, maxDistance: 10f, out var hit);

        Assert.That(hasHit, Is.True);
        Assert.That(hit.Distance, Is.EqualTo(5f - 1f / MathF.Cos(angle)).Within(1e-4f));
        Assert.That((hit.Normal - Vector3.Transform(Vector3.UnitY, orientation)).Length(), Is.LessThan(1e-5f));
    }
}
