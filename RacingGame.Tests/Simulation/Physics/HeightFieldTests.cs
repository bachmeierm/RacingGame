using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation.Physics;

namespace RacingGame.Tests.Simulation.Physics;

public sealed class HeightFieldTests
{
    private const int StepsPerSecond = 240;

    private static readonly Vector3 CarHalfSize = new(0.9f, 0.35f, 2.1f);

    [Test]
    public void FindsTheSameTrianglesAsAMesh([Range(0, 4)] int seed)
    {
        var random = new Random(seed);
        var field = CreateField(random, columns: 30, rows: 20);
        var mesh = CreateMesh(field);

        for (var i = 0; i < 500; i++)
        {
            // Also around the border and outside of the field.
            var center = field.Origin + new Vector3(
                random.NextSingle() * 80f - 10f, random.NextSingle() * 8f - 4f, random.NextSingle() * 60f - 10f);
            var halfSize = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 5f;

            var expected = Collect(mesh.FindNear(center, halfSize), halfSize);
            var actual = Collect(field.FindNear(center, halfSize), halfSize);

            Assert.That(actual, Has.Count.EqualTo(expected.Count));

            foreach (var triangle in expected)
            {
                Assert.That(actual.Any(other => IsSame(triangle, other)), $"{triangle} is missing.");
            }
        }
    }

    [Test]
    public void FastBodiesDoNotFallThroughTheTerrain(
        [Range(0, 39)] int seed,
        [Values(25f, 83f, 150f)] float speed,
        [Values(0.2f, 3f)] float steepness)
    {
        var random = new Random(seed);
        var road = TestData.Road.Samples;
        var start = road[random.Next(road.Length - 100)];
        var direction = random.NextSingle() * MathF.Tau;
        var body = new RigidBody(
            start.GetPose(height: 3f) with
            {
                Orientation = Quaternion.CreateFromYawPitchRoll(
                    random.NextSingle() * 6f, random.NextSingle() * 6f, random.NextSingle() * 6f)
            },
            CarHalfSize,
            mass: 1300f,
            friction: 0.4f)
        {
            LinearVelocity = Vector3.Normalize(
                new Vector3(MathF.Cos(direction), -steepness, MathF.Sin(direction))) * speed,
            AngularVelocity = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 5f
        };
        var world = new PhysicsWorld([], [body], terrain: TestData.Terrain);
        var isAlwaysAbove = true;

        for (var i = 0; i < 4 * StepsPerSecond; i++)
        {
            world.Step();

            // A ray from high above finds the surface. Below it, the body would be deeper than the hit.
            var position = world.Bodies[0].Pose.Position;
            var sky = position with { Y = 300 };
            isAlwaysAbove &= world.TryCastRay(sky, -Vector3.UnitY, 400f, out var hit) &&
                             300 - hit.Distance < position.Y;
        }

        Assert.That(isAlwaysAbove);
    }

    [Test]
    public void StepsOnTerrainDoNotAllocate()
    {
        var pose = TestData.Road.Samples[100].GetPose(height: 2f);
        var body = new RigidBody(pose, CarHalfSize, mass: 1300f, friction: 0.4f)
        {
            LinearVelocity = new Vector3(20f, 0f, -20f)
        };
        var world = new PhysicsWorld([], [body], terrain: TestData.Terrain);
        world.Step();

        var before = Allocations.StartMeasuring();

        for (var i = 0; i < 3 * StepsPerSecond; i++)
        {
            world.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
    }

    [Test]
    public void InvalidFieldsAreRejected()
    {
        Assert.That(() => new HeightField(0, 0, 1, 4, new float[4]), Throws.ArgumentException);
        Assert.That(() => new HeightField(0, 0, 2, 3, new float[5]), Throws.ArgumentException);
        Assert.That(() => new HeightField(0, 0, 2, 2, [0f, 1f, float.NaN, 0f]), Throws.ArgumentException);
        Assert.That(() => new HeightField(double.NaN, 0, 2, 2, new float[4]), Throws.ArgumentException);
    }

    private static HeightField CreateField(Random random, int columns, int rows)
    {
        var heights = new float[columns * rows];

        for (var i = 0; i < heights.Length; i++)
        {
            // Some flat parts, because flat edges are a special case.
            heights[i] = random.Next(3) == 0 ? 0f : random.NextSingle() * 4f - 2f;
        }

        return new HeightField(2400, -1800, columns, rows, heights);
    }

    private static TriangleMesh CreateMesh(HeightField field)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();

        for (var row = 0; row < field.Rows; row++)
        {
            for (var column = 0; column < field.Columns; column++)
            {
                vertices.Add(field.GetPoint(column, row));

                if (row < field.Rows - 1 && column < field.Columns - 1)
                {
                    var near = row * field.Columns + column;
                    var far = near + field.Columns;
                    indices.AddRange([near, far, far + 1, near, far + 1, near + 1]);
                }
            }
        }

        return new TriangleMesh(field.Origin, vertices.ToArray(), indices.ToArray());
    }

    /// <summary>Only keeps triangles that touch the box, because the height field tests whole cells.</summary>
    private static List<Triangle> Collect<TQuery>(TQuery query, Vector3 halfSize)
        where TQuery : ITriangleQuery, allows ref struct
    {
        var result = new List<Triangle>();

        while (query.TryGetNext(out var triangle))
        {
            var minimum = Vector3.Min(triangle.A, Vector3.Min(triangle.B, triangle.C));
            var maximum = Vector3.Max(triangle.A, Vector3.Max(triangle.B, triangle.C));

            if (Vector3.Clamp(Vector3.Zero, minimum - halfSize, maximum + halfSize) == Vector3.Zero)
            {
                result.Add(triangle);
            }
        }

        return result;
    }

    private static bool IsSame(in Triangle a, in Triangle b)
    {
        const float tolerance = 0.001f;

        return Vector3.Distance(a.A, b.A) < tolerance &&
               Vector3.Distance(a.B, b.B) < tolerance &&
               Vector3.Distance(a.C, b.C) < tolerance &&
               Vector3.Distance(a.Normal, b.Normal) < tolerance &&
               Vector3.Distance(a.MaxLeans, b.MaxLeans) < tolerance;
    }
}
