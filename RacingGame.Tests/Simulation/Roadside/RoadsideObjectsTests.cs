using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Roadside;

public sealed class RoadsideObjectsTests
{
    private const int StepsPerSecond = 240;

    // Far enough for the car to settle on its wheels first.
    private const float Distance = 20f;

    [Test]
    public void ACarKnocksObjectsOverAndHardlyLosesSpeedOrDirection(
        [Values] RoadsideKind kind,
        [Values(40f, 120f, 300f)] float speedKmh,
        [Values(0f, 0.8f)] float side)
    {
        Assume.That(TestData.IsAboveCars(kind), Is.False);
        var world = CreateWorld(speedKmh, new RoadsideObject(kind, side, -Distance, YawDegrees: 0f));
        var free = CreateWorld(speedKmh);
        var seconds = Distance / (speedKmh / 3.6f) + 1.5f;
        var knockOvers = 0;

        for (var i = 0; i < seconds * StepsPerSecond; i++)
        {
            world.Step();
            free.Step();
            knockOvers += world.KnockOvers.Length;
        }

        var car = world.Vehicles[0].Body;
        var expected = free.Vehicles[0].Body;
        var direction = Vector3.Normalize(car.LinearVelocity);
        TestContext.Out.WriteLine(
            $"{expected.LinearVelocity.Length() - car.LinearVelocity.Length():F2} m/s lost, " +
            $"{direction.X:F3} aside, {car.Pose.Position.Y - expected.Pose.Position.Y:F3} m higher.");

        Assert.That(knockOvers, Is.EqualTo(1));
        Assert.That(world.IsKnockedOver(0));
        Fragment[] fragments = LampHead.Exists(kind)
            ? [new Fragment(FragmentKind.RoadsideObject, 0), new Fragment(FragmentKind.LampHead, 0)]
            : [new Fragment(FragmentKind.RoadsideObject, 0)];
        Assert.That(world.Fragments.ToArray(), Is.EqualTo(fragments));
        Assert.That(car.LinearVelocity.Length(), Is.GreaterThan(expected.LinearVelocity.Length() * 0.93f));
        Assert.That(MathF.Abs(direction.X), Is.LessThan(0.03f));
        Assert.That(car.Pose.Position.Y, Is.EqualTo(expected.Pose.Position.Y).Within(0.05));
    }

    [Test]
    public void ObjectsNextToTheCarKeepStanding([Values] RoadsideKind kind)
    {
        // The car is less than 2 m wide.
        var side = 1.1f + StandingObject.GetHalfSize(kind).X;
        var world = CreateWorld(speedKmh: 300f, new RoadsideObject(kind, side, -Distance, YawDegrees: 0f));
        Step(world, steps: StepsPerSecond);

        Assert.That(world.Vehicles[0].Body.Pose.Position.Z, Is.LessThan(-Distance - 5));
        Assert.That(world.IsKnockedOver(0), Is.False);
        Assert.That(world.Fragments.IsEmpty);
    }

    [Test]
    public void TheHeadOfALampFallsToTheGroundNextToItsFoot()
    {
        var world = CreateWorld(
            speedKmh: 100f, new RoadsideObject(RoadsideKind.StreetLamp, X: 0, -Distance, YawDegrees: 0f));
        Step(world, steps: 5 * StepsPerSecond);
        var index = world.Fragments.IndexOf(new Fragment(FragmentKind.LampHead, 0));
        var head = world.GetInterpolatedFragmentPose(index, amount: 1f).Position;

        // The car and the pole are much further ahead.
        Assert.That(head.Y, Is.LessThan(1.5));
        Assert.That(MathF.Abs((float)head.Z + Distance), Is.LessThan(30f));
        Assert.That(world.Vehicles[0].Body.Pose.Position.Z, Is.LessThan(head.Z - 30));
    }

    [Test]
    public void EverythingStandsAgainAsSoonAsThePlayerIsFarAway()
    {
        RoadsideObject[] objects =
        [
            new(RoadsideKind.Lantern, X: 0, -Distance, YawDegrees: 0f),
            new(RoadsideKind.Bench, X: 0, -Distance - 5, YawDegrees: 0f),
            new(RoadsideKind.Hydrant, X: 500, -Distance, YawDegrees: 0f)
        ];
        var world = CreateWorld(speedKmh: 100f, objects);
        Step(world, steps: StepsPerSecond);
        Assert.That(world.Fragments.Length, Is.EqualTo(3));

        Restore(new WorldPosition(300, 0, -Distance));
        Assert.That(world.IsKnockedOver(0) && world.IsKnockedOver(1));

        Restore(new WorldPosition(500, 0, -Distance));
        Assert.That(world.IsKnockedOver(0) || world.IsKnockedOver(1), Is.False);
        Assert.That(world.Fragments.IsEmpty);

        void Restore(WorldPosition player)
        {
            for (var i = 0; i < objects.Length; i++)
            {
                world.RestoreDistantRoadside(player);
            }
        }
    }

    [Test]
    public void RestoringTheTrackPutsEverythingBackUp()
    {
        var item = new RoadsideObject(RoadsideKind.WarningBoard, X: 0, -Distance, YawDegrees: 0f);
        var world = CreateWorld(speedKmh: 100f, item);
        Step(world, steps: StepsPerSecond);
        Assert.That(world.IsKnockedOver(0));

        world.RestoreTrack();
        Assert.That(world.IsKnockedOver(0), Is.False);
        Assert.That(world.Fragments.IsEmpty);

        world.Vehicles[0].Reset(new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity), new Vector3(0f, 0f, -30f));
        Step(world, steps: StepsPerSecond);
        Assert.That(world.IsKnockedOver(0));
    }

    [Test]
    public void BarriersOfThePoliceOnlyStandAfterTheyWerePlaced()
    {
        var pose = new Pose(new WorldPosition(0, 0.5, -Distance), Quaternion.Identity);
        var world = new GameWorld([], [], [], roadside: [new StandingObject(RoadsideKind.PoliceBarrier, pose)]);
        Assert.That(world.IsKnockedOver(0));

        world.RestoreTrack();
        Assert.That(world.IsKnockedOver(0));

        world.PlaceRoadside(0, pose with { Position = new WorldPosition(3, 0.5, 0) });
        Assert.That(world.IsKnockedOver(0), Is.False);
        Assert.That(world.Roadside[0].Pose.Position.X, Is.EqualTo(3));

        world.RemoveRoadside(0);
        Assert.That(world.IsKnockedOver(0));
    }

    [Test]
    public void MoreObjectsThanFragmentsFitWithoutAllocating()
    {
        var objects = Enumerable.Range(0, GameWorld.MaxFragmentCount + 20).Select(i => new RoadsideObject(
            (RoadsideKind)(i % 4), X: 0.5 * (i % 3 - 1), Z: -Distance - 2 * i, YawDegrees: 0f)).ToArray();
        var world = CreateWorld(speedKmh: 200f, objects);
        world.Vehicles[0].Input = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);
        Step(world, steps: 10);

        var before = Allocations.StartMeasuring();
        Step(world, steps: 6 * StepsPerSecond);
        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);

        Assert.That(world.Fragments.Length, Is.EqualTo(GameWorld.MaxFragmentCount));
        Assert.That(Enumerable.Range(0, objects.Length).All(world.IsKnockedOver));
    }

    [Test]
    public void ObjectsStandUprightOnTheRoadItsEdgeAndTheTerrain([Values(0f, 6f, 9f, 15f, 40f)] float across)
    {
        var road = TestData.Road;
        ref readonly var sample = ref road.Samples[60];
        var target = sample.Center + sample.Right * across;
        var item = new RoadsideObject(RoadsideKind.Lantern, target.X, target.Z, YawDegrees: 30f);

        var standing = StandingObject.Place([item], road, TestData.Terrain)[0];
        var foot = standing.Pose.Position + Vector3.UnitY * -standing.HalfSize.Y;

        // The car cannot see any other ground than this one.
        var world = new GameWorld([], [], [], [RoadProfile.CreateCollision(road)], TestData.Terrain);
        Assert.That(world.TryCastRay(foot + Vector3.UnitY * 0.3f, -Vector3.UnitY, maxDistance: 1f, out var hit));
        Assert.That(hit.Distance, Is.EqualTo(0.3f).Within(0.05f));
        Assert.That(Vector3.Transform(Vector3.UnitY, standing.Pose.Orientation).Y, Is.EqualTo(1f).Within(1e-5f));
    }

    private static GameWorld CreateWorld(float speedKmh, params RoadsideObject[] objects)
    {
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity),
            new Vector3(0f, 0f, -speedKmh / 3.6f));
        var standing = objects.Select(item => new StandingObject(
            item.Kind,
            new Pose(
                new WorldPosition(item.X, StandingObject.GetHalfSize(item.Kind).Y, item.Z), Quaternion.Identity)));

        var world = new GameWorld([], [start], [], roadside: standing.ToArray());

        for (var i = 0; i < objects.Length; i++)
        {
            // Barriers only stand where the police has put them.
            if (objects[i].Kind == RoadsideKind.PoliceBarrier)
            {
                world.PlaceRoadside(i, world.Roadside[i].Pose);
            }
        }

        return world;
    }

    private static void Step(GameWorld world, int steps)
    {
        for (var i = 0; i < steps; i++)
        {
            world.Step();
        }
    }
}
