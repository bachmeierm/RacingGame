using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Roads;

public sealed class BreakableRailTests
{
    private const int StepsPerSecond = 240;

    // The inner side of the guardrail in meters from the center line.
    private const float RailDistance = 4f;

    [Test]
    public void AnImpactBreaksTheGuardrailOnlyAboveTheLimit(
        [Values(60f, 120f, 250f)] float speedKmh,
        [Values(-1f, 1f)] float side,
        [Values(0.7f, 1.2f)] float shareOfLimit)
    {
        var world = CreateWorld(side, speedKmh, shareOfLimit);
        var hasBroken = false;

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            hasBroken |= !world.Breaks.IsEmpty;
        }

        var isBeyond = world.Vehicles[0].Body.Pose.Position.X * side > RailDistance;
        Assert.That(hasBroken, Is.EqualTo(shareOfLimit > 1f));
        Assert.That(isBeyond, Is.EqualTo(shareOfLimit > 1f));
    }

    [Test]
    public void BreakingThroughCostsSpeedAndLeavesTheOtherPiecesStanding()
    {
        var world = CreateWorld(side: 1f, speedKmh: 150f, shareOfLimit: 1.5f);
        var car = world.Vehicles[0];
        var before = car.Body.LinearVelocity.Length();
        var breaks = 0;

        for (var i = 0; i < StepsPerSecond / 2; i++)
        {
            world.Step();
            breaks += world.Breaks.Length;
        }

        var broken = world.RailParts.ToArray().Where(part => world.IsBroken(part)).ToArray();

        Assert.That(breaks, Is.InRange(1, 6));
        Assert.That(broken.Select(part => part.Piece).Distinct().Count(), Is.EqualTo(breaks));
        Assert.That(world.Fragments.Length, Is.EqualTo(broken.Length));
        Assert.That(broken.Select(part => part.Pose.Position.Z).Max() - broken.Min(part => part.Pose.Position.Z),
            Is.LessThan(25));
        Assert.That(car.Body.LinearVelocity.Length(), Is.InRange(before * 0.5f, before * 0.95f));
    }

    [Test]
    public void ACarGoesOverTheEdgeWithoutTumblingWildly([Values(120f, 200f)] float speedKmh)
    {
        var world = CreateWorld(side: 1f, speedKmh, shareOfLimit: 1.5f);
        var fastestSpin = 0f;

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
            fastestSpin = MathF.Max(fastestSpin, world.Vehicles[0].Body.AngularVelocity.Length());
        }

        TestContext.Out.WriteLine($"Fastest spin {fastestSpin:F1} rad/s.");
        Assert.That(fastestSpin, Is.InRange(0.3f, 8f));
    }

    [Test]
    public void FixedGuardrailsNeverBreak()
    {
        var world = CreateWorld(side: 1f, speedKmh: 250f, shareOfLimit: 3f, RoadBarrier.Guardrail);

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
            Assert.That(world.Breaks.IsEmpty);
        }

        Assert.That(world.RailParts.IsEmpty);
        Assert.That(world.Vehicles[0].Body.Pose.Position.X, Is.LessThan(RailDistance));
    }

    [Test]
    public void AJointWithAFixedGuardrailDoesNotCatchCars(
        [Values(20f, 55f)] float speed,
        [Values(false, true)] bool isReversed)
    {
        // The two kinds take turns every 20 m.
        var points = Enumerable.Range(0, 12).Select(i => CreatePoint(
            -20 * i, i % 2 == 0 ? RoadBarrier.Guardrail : RoadBarrier.BreakableGuardrail)).ToArray();
        var road = new Road(points);
        var direction = isReversed ? Vector3.UnitZ : -Vector3.UnitZ;
        var start = new WorldPosition(RailDistance - 0.95, 20.4, isReversed ? -210 : -10);
        var body = new RigidBody(
            new Pose(start, Quaternion.Identity), new Vector3(0.9f, 0.35f, 2.1f), mass: 1300f, friction: 0f)
        {
            LinearVelocity = direction * speed + Vector3.UnitX,
            BreaksBarriers = true
        };
        var world = new PhysicsWorld([], [body], [RoadProfile.CreateCollision(road)])
        {
            BarrierSettings = TestData.BarrierSettings
        };

        for (var i = 0; i < 190f / speed * StepsPerSecond; i++)
        {
            var before = Vector3.Dot(world.Bodies[0].LinearVelocity, direction);
            world.GetBody(0).LinearVelocity += Vector3.UnitX * (3f / StepsPerSecond);
            world.Step();

            Assert.That(Vector3.Dot(world.Bodies[0].LinearVelocity, direction), Is.GreaterThan(before * 0.99f));
        }

        Assert.That(world.Bodies[0].Pose.Position.X, Is.InRange(RailDistance - 0.95, RailDistance - 0.85));
    }

    [Test]
    public void NothingTouchesABrokenPieceUntilItIsRestored()
    {
        var body = new RigidBody(
            new Pose(new WorldPosition(2, 20.5, -30), Quaternion.Identity),
            new Vector3(0.9f, 0.35f, 2.1f),
            mass: 1300f,
            friction: 0f)
        {
            LinearVelocity = new Vector3(20f, 0f, 0f),
            BreaksBarriers = true
        };
        var world = new PhysicsWorld(
            [], [body], [RoadProfile.CreateCollision(CreateRoad(RoadBarrier.BreakableGuardrail))])
        {
            BarrierSettings = TestData.BarrierSettings
        };
        var origin = new WorldPosition(0, 20.5, -30);
        Assert.That(world.TryCastRay(origin, Vector3.UnitX, 10f, out _));

        for (var i = 0; i < StepsPerSecond / 2; i++)
        {
            world.Step();
        }

        Assert.That(world.TryCastRay(origin, Vector3.UnitX, 10f, out _), Is.False);

        world.RestorePieces();
        Assert.That(world.TryCastRay(origin, Vector3.UnitX, 10f, out _));
    }

    [Test]
    public void RestoredGuardrailsHoldAgain()
    {
        var world = CreateWorld(side: 1f, speedKmh: 150f, shareOfLimit: 1.5f);
        var start = world.Vehicles[0].Body;
        Run(world, StepsPerSecond);
        Assert.That(world.Fragments.Length, Is.Positive);

        world.RestoreTrack();
        Assert.That(world.Fragments.Length, Is.Zero);
        Assert.That(world.RailParts.ToArray().Any(part => world.IsBroken(part)), Is.False);

        // Light enough to be held by an intact guardrail, but not by one that is already broken.
        world.Vehicles[0].Reset(start.Pose, new Vector3(4f, 0f, -30f));
        Run(world, StepsPerSecond);
        Assert.That(world.Vehicles[0].Body.Pose.Position.X, Is.LessThan(RailDistance));
        Assert.That(world.Fragments.Length, Is.Zero);
    }

    [Test]
    public void TheNumberOfFragmentsIsLimitedAndNothingIsAllocated()
    {
        var world = CreateWorld(side: 1f, speedKmh: 200f, shareOfLimit: 1.5f);
        var start = world.Vehicles[0].Body;
        Run(world, StepsPerSecond);
        var before = Allocations.StartMeasuring();

        // Breaks through at several places in a row.
        for (var i = 1; i < 6; i++)
        {
            var pose = start.Pose with { Position = start.Pose.Position + new Vector3(0f, 0f, -35f * i) };
            world.Vehicles[0].Reset(pose, start.LinearVelocity);
            Run(world, StepsPerSecond);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(world.Fragments.Length, Is.EqualTo(GameWorld.MaxFragmentCount));

        for (var i = 0; i < world.Fragments.Length; i++)
        {
            var position = world.GetInterpolatedFragmentPose(i, 1f).Position;
            Assert.That(double.IsFinite(position.X + position.Y + position.Z));
            Assert.That(position.Y, Is.GreaterThan(0));
        }
    }

    [Test]
    public void TheSameImpactAlwaysHasTheSameResult()
    {
        var first = CreateWorld(side: 1f, speedKmh: 180f, shareOfLimit: 1.5f);
        var second = CreateWorld(side: 1f, speedKmh: 180f, shareOfLimit: 1.5f);
        Run(first, 2 * StepsPerSecond);
        Run(second, 2 * StepsPerSecond);

        Assert.That(first.Fragments.Length, Is.Positive);
        Assert.That(second.Vehicles[0].Body, Is.EqualTo(first.Vehicles[0].Body));

        for (var i = 0; i < first.Fragments.Length; i++)
        {
            Assert.That(
                second.GetInterpolatedFragmentPose(i, 1f), Is.EqualTo(first.GetInterpolatedFragmentPose(i, 1f)));
        }
    }

    [Test]
    public void TheBeamsFollowTheWholeGuardrailAndEveryPieceHasAPost()
    {
        var road = CreateRoad(RoadBarrier.BreakableGuardrail);
        var pieces = BreakableRails.GetPieces(road.Samples);
        var parts = BreakableRails.CreateParts(road);

        // Two sides with a length of 300 m.
        var beams = parts.Where(part => !part.IsPost).ToArray();
        Assert.That(beams.Sum(part => part.HalfSize.Z * 2f), Is.EqualTo(2 * 300f).Within(0.1f));
        Assert.That(
            parts.Where(part => part.IsPost).Select(part => part.Piece).Distinct().Count(),
            Is.EqualTo(pieces.Count));
        Assert.That(parts.Select(part => part.Piece), Is.Ordered);
        Assert.That(pieces.Select(piece => piece.Last - piece.First), Is.All.InRange(3, 6));

        // The two sides do not touch each other.
        var lastLeft = pieces.FindLastIndex(piece => piece.Body.IsLeft);
        Assert.That(pieces[lastLeft + 1].Number, Is.EqualTo(pieces[lastLeft].Number + 2));
    }

    [Test]
    public void ThePartsAreInsideOfTheShapeThatCarsCollideWith()
    {
        foreach (var part in BreakableRails.CreateParts(CreateRoad(RoadBarrier.BreakableGuardrail)))
        {
            // The road runs straight along Z at a height of 20 m. Both ends of the rails bend away from it.
            const float maxBend = 0.3f;
            var towardsRoad = Vector3.Transform(Vector3.UnitX, part.Pose.Orientation);
            var distance = Math.Abs(part.Pose.Position.X);

            Assert.That(towardsRoad.X * part.Pose.Position.X, Is.Negative);
            Assert.That(distance - part.HalfSize.X, Is.GreaterThan(RailDistance - 0.001));
            Assert.That(
                distance + part.HalfSize.X, Is.LessThan(RailDistance + RoadProfile.GuardrailThickness + maxBend));
            Assert.That(
                part.Pose.Position.Y + part.HalfSize.Y, Is.LessThan(20 + RoadProfile.GuardrailHeight + 0.001));
            Assert.That(part.Pose.Position.Y - part.HalfSize.Y, Is.GreaterThan(20 - 0.001));
        }
    }

    private static void Run(GameWorld world, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            world.Step();
        }
    }

    private static Road CreateRoad(RoadBarrier barrier) => new([CreatePoint(0, barrier), CreatePoint(-300, barrier)]);

    private static RoadPoint CreatePoint(double z, RoadBarrier barrier)
    {
        var side = new RoadSide(RoadShoulder.Hatched, ShoulderWidth: 0f, barrier, SlopeWidth: 10f);
        return new RoadPoint(0, 20, z, RailDistance * 2f, BankDegrees: 0f, side, side);
    }

    /// <summary>Creates a car that flies towards the guardrail beside it, pointing in the direction it moves.</summary>
    /// <param name="side">1 for the guardrail on the right, -1 for the left one.</param>
    /// <param name="speedKmh">The speed of the car.</param>
    /// <param name="shareOfLimit">The speed towards the guardrail as a share of what it withstands.</param>
    /// <param name="barrier">The kind of guardrail.</param>
    private static GameWorld CreateWorld(
        float side,
        float speedKmh,
        float shareOfLimit,
        RoadBarrier barrier = RoadBarrier.BreakableGuardrail)
    {
        var road = CreateRoad(barrier);
        var towards = shareOfLimit * TestData.BarrierSettings.GuardrailBreakSpeedKmh / speedKmh;
        var direction = new Vector3(side * towards, 0f, -MathF.Sqrt(1f - towards * towards));
        var pose = new Pose(
            new WorldPosition(side * 1.2, 20.5, -30),
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, -side * MathF.Asin(towards)));
        var start = new VehicleStart(TestData.CarSettings, pose, direction * speedKmh / 3.6f);

        return new GameWorld(
            [],
            [start],
            [],
            [RoadProfile.CreateCollision(road)],
            terrain: null,
            BreakableRails.CreateParts(road),
            TestData.BarrierSettings);
    }
}
