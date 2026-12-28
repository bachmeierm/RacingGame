using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Roads;

public sealed class RoadTests
{
    private const int StepsPerSecond = 240;

    private static readonly Vector3 CarHalfSize = new(0.9f, 0.35f, 2.1f);

    [Test]
    public void SamplesFollowTheRoadEvenlyAndSmoothly()
    {
        var samples = TestData.Road.Samples;

        for (var i = 0; i < samples.Length; i++)
        {
            Assert.That(samples[i].Forward.Length(), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(samples[i].Right.Length(), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(Vector3.Dot(samples[i].Forward, samples[i].Right), Is.Zero.Within(0.0001f));
            Assert.That(samples[i].Up.Y, Is.GreaterThan(0.8f));

            if (i == 0)
            {
                continue;
            }

            var step = (samples[i].Center - samples[i - 1].Center).Length();
            Assert.That(step, Is.InRange(0.8f * Road.SampleDistance, 1.01f * Road.SampleDistance));
            Assert.That(samples[i].Distance - samples[i - 1].Distance, Is.EqualTo(step).Within(0.02f));
            Assert.That(Vector3.Dot(samples[i].Forward, samples[i - 1].Forward), Is.GreaterThan(0.98f));
        }
    }

    [Test]
    public void RoadPassesThroughItsPointsWithTheirValues()
    {
        RoadPoint[] points =
        [
            CreatePoint(1000, 5, -2000, width: 8f),
            CreatePoint(1010, 7, -2050) with { Left = CreateSide(RoadBarrier.Guardrail), BankDegrees = 10f },
            CreatePoint(1060, 4, -2080, width: 12f)
        ];
        var samples = new Road(points).Samples;
        var middle = FindClosest(samples, points[1].GetPosition());

        Assert.That((samples[0].Center - points[0].GetPosition()).Length(), Is.LessThan(0.001f));
        Assert.That((samples[^1].Center - points[2].GetPosition()).Length(), Is.LessThan(0.001f));
        Assert.That((samples[middle].Center - points[1].GetPosition()).Length(), Is.LessThan(0.001f));
        Assert.That(samples[0].Width, Is.EqualTo(8f));
        Assert.That(samples[^1].Width, Is.EqualTo(12f));
        Assert.That(samples[middle - 1].LeftSide.Barrier, Is.EqualTo(RoadBarrier.None));
        Assert.That(samples[middle].LeftSide.Barrier, Is.EqualTo(RoadBarrier.Guardrail));

        // Positive banking lifts the left edge.
        Assert.That(MathF.Asin(-samples[middle].Right.Y) * 180f / MathF.PI, Is.EqualTo(10f).Within(0.01f));
    }

    [Test]
    public void InvalidRoadsAreRejected()
    {
        var start = CreatePoint(0, 0, 0);

        AssertRejected("two points", start);
        AssertRejected("apart", start, CreatePoint(0, 0, -1));
        AssertRejected("width of point 1", start, CreatePoint(0, 0, -50, width: 0f));
        AssertRejected("width of point 1", start, CreatePoint(0, 0, -50, width: float.NaN));
        AssertRejected("banking", start, CreatePoint(0, 0, -50) with { BankDegrees = 80f });
        AssertRejected("slope widths", start, CreatePoint(0, 0, -50) with { Left = CreateSide(slopeWidth: 0f) });
        AssertRejected(
            "shoulder widths", start, CreatePoint(0, 0, -50) with { Right = CreateSide(shoulderWidth: -1f) });
        AssertRejected("too steep", start, CreatePoint(0, 50, -50));
        AssertRejected("too tight", start, CreatePoint(0, 0, -30), CreatePoint(3, 0, -32), CreatePoint(3, 0, 0));
    }

    [Test]
    public void BarriersStandBehindTheShoulders([Values(-1f, 1f)] float side)
    {
        var left = CreateSide(RoadBarrier.Guardrail, shoulderWidth: 2f);
        var right = CreateSide(RoadBarrier.Guardrail, shoulderWidth: 5f);
        var start = CreatePoint(0, 20, 0) with { Left = left, Right = right };
        var road = new Road([start, start with { Z = -50 }]);
        var world = new PhysicsWorld([], [], [RoadProfile.CreateCollision(road)]);
        var origin = new WorldPosition(0, 20.5, -25);

        Assert.That(world.TryCastRay(origin, Vector3.UnitX * side, 50f, out var hit));
        Assert.That(hit.Distance, Is.EqualTo(side < 0f ? 6f : 9f).Within(0.001f));

        var aboveTheShoulder = origin + new Vector3((hit.Distance - 0.1f) * side, 0f, 0f);
        Assert.That(world.TryCastRay(aboveTheShoulder, -Vector3.UnitY, 50f, out hit));
        Assert.That(hit.Distance, Is.EqualTo(0.5f).Within(0.001f));
    }

    [TestCase(RoadShoulder.Hatched, 3f, false)]
    [TestCase(RoadShoulder.Gravel, 3f, true)]
    [TestCase(RoadShoulder.Dirt, 3f, true)]
    [TestCase(RoadShoulder.Gravel, 0f, false)]
    public void OnlyTheShouldersAreLoose(RoadShoulder shoulder, float width, bool isLoose)
    {
        // Only on the right.
        var start = CreatePoint(0, 20, 0) with
        {
            Right = new RoadSide(shoulder, width, RoadBarrier.None, SlopeWidth: 10f)
        };
        var world = new PhysicsWorld(
            [], [], [RoadProfile.CreateCollision(new Road([start, start with { Z = -50 }]))]);

        foreach (var across in (float[])[-4.2f, -3.9f, 0f, 3.9f, 4.2f, 4.2f + width])
        {
            Assert.That(world.TryCastRay(new WorldPosition(across, 21, -25.3), -Vector3.UnitY, 5f, out var hit));
            Assert.That(hit.IsLoose, Is.EqualTo(isLoose && across > 4f), $"{across} m across.");
        }
    }

    [Test]
    public void RockNeedsMoreRoomInsideOfACurveThanAGuardrail()
    {
        // A left turn with a radius of 13 m, but only about 7 m next to its ends.
        RoadPoint[] CreateTurn(RoadBarrier inside) =>
        [
            .. Enumerable.Range(0, 7).Select(i => i * MathF.PI / 6f).Select(angle =>
                CreatePoint(13f * MathF.Cos(angle), 0, -13f * MathF.Sin(angle)) with { Left = CreateSide(inside) })
        ];

        Assert.That(() => new Road(CreateTurn(RoadBarrier.Guardrail)), Throws.Nothing);
        AssertRejected("too tight", CreateTurn(RoadBarrier.Rock));
    }

    [Test]
    public void VehicleDrivesTheWholeTestRoadOnItsWheels([Values(40f, 60f)] float speedKmh)
    {
        var (world, samples) = CreateWorld(TestData.Road, startSample: 5);
        var car = world.Vehicles[0];
        var closest = 5;
        var steps = 0;

        while (closest < samples.Length - 15)
        {
            Assert.That(steps++, Is.LessThan(180 * StepsPerSecond), $"The car is stuck at sample {closest}.");

            closest = Advance(samples, closest, car.Body.Pose.Position);
            car.Input = Steer(car, samples[Math.Min(closest + 9, samples.Length - 1)].Center, speedKmh);
            world.Step();

            var offset = car.Body.Pose.Position - samples[closest].Center;
            Assert.That(Vector3.Dot(offset, samples[closest].Up), Is.InRange(0.2f, 1.2f), $"At sample {closest}.");
            Assert.That(Vector3.Transform(Vector3.UnitY, car.Body.Pose.Orientation).Y, Is.GreaterThan(0.8f));
        }
    }

    [Test]
    public void BarriersStopFastCars(
        [Values(RoadBarrier.Guardrail, RoadBarrier.Rock)] RoadBarrier barrier,
        [Values(80f, 300f)] float speedKmh,
        [Values(5f, 20f, 45f, 90f)] float angleDegrees,
        [Values(-1f, 1f)] float side,
        [Values(false, true)] bool isCurve)
    {
        var road = isCurve ? CreateCurve(barrier) : CreateStraight(barrier);
        var start = road.Samples[60];
        var angle = -side * angleDegrees * MathF.PI / 180f;
        var pose = start.GetPose(height: CarHalfSize.Y + 0.05f);
        var turn = Quaternion.CreateFromAxisAngle(start.Up, angle);
        var body = new RigidBody(
            pose with { Orientation = Quaternion.Normalize(turn * pose.Orientation) },
            CarHalfSize,
            mass: 1300f,
            friction: 0.4f)
        {
            LinearVelocity = Vector3.Transform(start.Forward, turn) * speedKmh / 3.6f
        };
        var world = new PhysicsWorld([], [body], [RoadProfile.CreateCollision(road)]);
        var closest = 60;

        for (var i = 0; i < StepsPerSecond && closest < road.Samples.Length - 5; i++)
        {
            world.Step();
            closest = Advance(road.Samples, closest, world.Bodies[0].Pose.Position);

            var sample = road.Samples[closest];
            var offset = world.Bodies[0].Pose.Position - sample.Center;
            var isBeyond = MathF.Abs(Vector3.Dot(offset, sample.Right)) > sample.Width / 2f + 0.3f;
            var height = Vector3.Dot(offset, sample.Up);

            Assert.That(height, Is.GreaterThan(0f), "The body fell through the road.");
            Assert.That(!isBeyond || height > RoadProfile.GuardrailHeight, "The body passed through the barrier.");
        }
    }

    [Test]
    public void BodyScrapesAlongTheBarrierOfACurveWithoutGettingCaught(
        [Values(RoadBarrier.Guardrail, RoadBarrier.Rock)] RoadBarrier barrier,
        [Values(10f, 30f, 60f)] float speed,
        [Range(0, 9)] int seed)
    {
        var road = CreateCurve(barrier);
        var start = road.Samples[20 + seed * 3];
        var pose = start.GetPose(height: CarHalfSize.Y + 0.01f);
        var body = new RigidBody(
            pose with { Position = pose.Position + start.Right * (2.5f + seed * 0.1f) },
            CarHalfSize,
            mass: 1300f,
            friction: 0f) { LinearVelocity = start.Forward * speed };
        var world = new PhysicsWorld([], [body], [RoadProfile.CreateCollision(road)]);
        var closest = 0;

        for (var i = 0; i < 3 * StepsPerSecond && closest < road.Samples.Length - 10; i++)
        {
            var before = world.Bodies[0].LinearVelocity.Length();
            world.Step();
            closest = Advance(road.Samples, closest, world.Bodies[0].Pose.Position);

            // The first touch is a real impact, but it only costs the small part of the speed towards the rail.
            Assert.That(world.Bodies[0].LinearVelocity.Length(), Is.GreaterThan(before * 0.9f - 0.05f));
        }

        Assert.That(world.Bodies[0].LinearVelocity.Length(), Is.GreaterThan(speed * 0.7f));
    }

    [Test]
    public void BodyScrapesPastTheEndsOfARockFaceWithoutGettingCaught(
        [Values(10f, 30f, 60f)] float speed,
        [Values(-1f, 1f)] float side,
        [Values(false, true)] bool isReversed,
        [Values(0f, 2f)] float yawDegrees)
    {
        // Guardrails and rocks take turns every 20 m.
        var points = new RoadPoint[14];

        for (var i = 0; i < points.Length; i++)
        {
            var barrier = i % 2 == 0 ? RoadBarrier.Guardrail : RoadBarrier.Rock;
            points[i] = CreatePoint(0, 20, -20 * i) with { Left = CreateSide(barrier), Right = CreateSide(barrier) };
        }

        var road = new Road(points);
        var start = road.Samples[isReversed ? 250 : 10];
        var pose = start.GetPose(height: CarHalfSize.Y + 0.01f);
        var direction = isReversed ? -start.Forward : start.Forward;
        var body = new RigidBody(
            new Pose(
                pose.Position + start.Right * (side * 2.9f),
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, yawDegrees * MathF.PI / 180f)),
            CarHalfSize,
            mass: 1300f,
            friction: 0f) { LinearVelocity = direction * speed + start.Right * side };
        var world = new PhysicsWorld([], [body], [RoadProfile.CreateCollision(road)]);
        var hasTouched = false;

        for (var i = 0; i < 230f / speed * StepsPerSecond; i++)
        {
            var before = Vector3.Dot(world.Bodies[0].LinearVelocity, direction);

            // Keeps pushing towards the barrier like a driver who steers against it.
            world.GetBody(0).LinearVelocity += start.Right * (side * 3f / StepsPerSecond);
            world.Step();

            Assert.That(Vector3.Dot(world.Bodies[0].LinearVelocity, direction), Is.GreaterThan(before * 0.97f));
            hasTouched |= MathF.Abs((float)world.Bodies[0].Pose.Position.X) > 3f;
        }

        Assert.That(hasTouched, "The body never came close to the barrier.");
        Assert.That(Vector3.Dot(world.Bodies[0].LinearVelocity, direction), Is.GreaterThan(speed * 0.85f));
    }

    private static RoadPoint CreatePoint(double x, double y, double z, float width = 8f) =>
        new(x, y, z, width, 0f, CreateSide(), CreateSide());

    private static RoadSide CreateSide(
        RoadBarrier barrier = RoadBarrier.None,
        float shoulderWidth = 0f,
        float slopeWidth = 10f) => new(RoadShoulder.Hatched, shoulderWidth, barrier, slopeWidth);

    private static Road CreateStraight(RoadBarrier barrier)
    {
        var point = CreatePoint(0, 20, 0) with { Left = CreateSide(barrier), Right = CreateSide(barrier) };
        return new Road([point, point with { Z = -300 }]);
    }

    /// <summary>Creates a banked left turn with a radius of 80 m that leads downhill.</summary>
    private static Road CreateCurve(RoadBarrier barrier)
    {
        var points = new RoadPoint[9];

        for (var i = 0; i < points.Length; i++)
        {
            var angle = i * MathF.PI / 8f;
            points[i] = CreatePoint(80 * Math.Cos(angle), 40 - 2 * i, -80 * Math.Sin(angle), width: 9f) with
            {
                BankDegrees = -4f,
                Left = CreateSide(barrier),
                Right = CreateSide(barrier)
            };
        }

        return new Road(points);
    }

    private static void AssertRejected(string message, params RoadPoint[] points) =>
        Assert.That(() => new Road(points), Throws.ArgumentException.With.Message.Contains(message));

    private static (GameWorld World, RoadSample[] Samples) CreateWorld(Road road, int startSample)
    {
        var start = new VehicleStart(
            TestData.CarSettings, road.Samples[startSample].GetPose(height: 0.5f), Velocity: Vector3.Zero);

        var world = new GameWorld([], [start], [], [RoadProfile.CreateCollision(road)], TestData.Terrain);

        return (world, road.Samples.ToArray());
    }

    private static int FindClosest(ReadOnlySpan<RoadSample> samples, WorldPosition position)
    {
        var closest = 0;

        for (var i = 1; i < samples.Length; i++)
        {
            if ((samples[i].Center - position).Length() < (samples[closest].Center - position).Length())
            {
                closest = i;
            }
        }

        return closest;
    }

    /// <summary>Moves on to the closest sample ahead, without jumping to another part of the road.</summary>
    private static int Advance(ReadOnlySpan<RoadSample> samples, int closest, WorldPosition position)
    {
        while (closest < samples.Length - 1 &&
               (samples[closest + 1].Center - position).Length() <= (samples[closest].Center - position).Length())
        {
            closest++;
        }

        return closest;
    }

    private static VehicleInput Steer(Vehicle car, WorldPosition target, float speedKmh)
    {
        var toTarget = Vector3.Transform(
            target - car.Body.Pose.Position, Quaternion.Conjugate(car.Body.Pose.Orientation));
        var isTooSlow = car.ForwardSpeed * 3.6f < speedKmh;

        return new VehicleInput(
            Throttle: isTooSlow ? 0.5f : 0f,
            Brake: isTooSlow ? 0f : 0.2f,
            Steering: Math.Clamp(3f * MathF.Atan2(toTarget.X, -toTarget.Z), -1f, 1f));
    }
}
