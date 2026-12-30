using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Nature;

public sealed class NatureCollisionTests
{
    private const int StepsPerSecond = 240;
    private const float Distance = 25f;

    [Test]
    public void TreesAndLargeRocksStopACar(
        [Values(NatureKind.Pine, NatureKind.DeadTree, NatureKind.Rock)] NatureKind kind,
        [Values(0, 1, 2)] int variant,
        [Values(60f, 150f, 300f)] float speedKmh,
        [Values(0f, 0.5f)] float side)
    {
        // As high as the car, so that it cannot jump over the rock.
        var scale = kind == NatureKind.Rock ? 2.5f : 1f;
        var world = CreateWorld(speedKmh, Create(kind, variant, scale, side));
        var car = world.Vehicles[0];

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            var position = car.Body.Pose.Position;
            var place = $"After {i} steps at {position}.";

            Assert.That(car.Body.LinearVelocity.Length(), Is.LessThan(speedKmh / 3.6f + 5f), place);
            Assert.That(position.Y, Is.GreaterThan(0), place);

            // It may slide past, but its center never enters the trunk.
            var (x, z) = (position.X - side, position.Z + Distance);
            Assert.That(position.Y > 5 || Math.Sqrt(x * x + z * z) > NatureCollision.TrunkRadius, place);
        }

        Assert.That(car.Body.LinearVelocity.Length(), Is.LessThan(speedKmh / 3.6f * 0.75f));
    }

    [Test]
    public void BushesAndSmallRocksDoNotSlowACarDown()
    {
        PlacedNature[] objects =
        [
            Create(NatureKind.Bush, variant: 0, scale: 2f, side: 0f), Create(NatureKind.Rock, 0, scale: 0.4f, side: 0f)
        ];

        Assert.That(NatureCollision.Create(objects), Is.Empty);
    }

    [TestCase(NatureKind.Pine, 0.7f, ExpectedResult = true)]
    [TestCase(NatureKind.Pine, 0.9f, ExpectedResult = false)]
    [TestCase(NatureKind.StreetTree, 1.2f, ExpectedResult = true)]
    [TestCase(NatureKind.Oak, 1f, ExpectedResult = false)]
    [TestCase(NatureKind.Rock, 0.7f, ExpectedResult = false)]
    public bool OnlySmallTreesGiveWay(NatureKind kind, float scale)
    {
        var item = Create(kind, variant: 0, scale, side: 0f);
        Assert.That(NatureCollision.Create([item]), item.IsSmallTree ? Is.Empty : Is.Not.Empty);

        return item.IsSmallTree;
    }

    [Test]
    public void TheCameraLooksPastTrunksButNotThroughRocks()
    {
        var tree = CreateWorld(speedKmh: 0f, Create(NatureKind.Pine, variant: 0, scale: 1f, side: 0f));
        var rock = CreateWorld(speedKmh: 0f, Create(NatureKind.Rock, variant: 0, scale: 2f, side: 0f));
        var eye = new WorldPosition(0, 1, -Distance + 10);

        Assert.That(tree.TryCastRay(eye, -Vector3.UnitZ, maxDistance: 20f, out _), Is.False);
        Assert.That(rock.TryCastRay(eye, -Vector3.UnitZ, maxDistance: 20f, out var hit));
        Assert.That(hit.Distance, Is.InRange(7f, 9f));
    }

    private static PlacedNature Create(NatureKind kind, int variant, float scale, float side) =>
        new(kind, variant, new WorldPosition(side, 0, -Distance), Yaw: 0.3f, scale);

    /// <summary>Creates a car on a plane that drives towards the object.</summary>
    private static GameWorld CreateWorld(float speedKmh, PlacedNature item)
    {
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity),
            new Vector3(0f, 0f, -speedKmh / 3.6f));

        return new GameWorld([], [start], [], NatureCollision.Create([item]).ToArray());
    }
}
