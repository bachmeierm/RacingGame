using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Simulation.Police;

public sealed class PursuitBreakerTests
{
    private const int StepsPerSecond = 240;

    // The road runs along Z, the rack stands to the right of it and points to -X.
    private static readonly Pose Rack = new(
        new WorldPosition(0, 0, -20), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -MathF.PI / 2f));

    private static readonly WorldPosition Road = new(-8, 0.5, -20);

    [TestCase(60f)]
    [TestCase(200f)]
    public void ARammedPostLetsEverythingFallOntoTheRoad(float speedKmh)
    {
        var world = CreateWorld(speedKmh);
        var breakers = new PursuitBreakers(world);
        Assert.That(breakers.Count, Is.EqualTo(1));
        Assert.That(breakers.IsReady(0));

        var hasHit = false;
        var piecesOnRoad = new HashSet<int>();

        for (var i = 0; i < 6 * StepsPerSecond; i++)
        {
            world.Step();
            breakers.Step();
            hasHit |= breakers.Hits(Road);
            Assert.That(breakers.Hits(Road + new Vector3(0f, 0f, 40f)), Is.False);

            for (var fragment = 0; fragment < world.Fragments.Length; fragment++)
            {
                if (world.GetInterpolatedFragmentPose(fragment, 1f).Position.X < -4)
                {
                    piecesOnRoad.Add(fragment);
                }
            }
        }

        Assert.That(hasHit);
        Assert.That(breakers.IsReady(0), Is.False);
        Assert.That(breakers.IsFalling, Is.False);
        Assert.That(world.Fragments.Length, Is.EqualTo(PursuitBreakerParts.Count));
        Assert.That(piecesOnRoad, Has.Count.GreaterThan(4));
        Assert.That(world.Vehicles[0].ForwardSpeed, Is.GreaterThan(5f), "The player gets away.");
    }

    [Test]
    public void ACarOnTheRoadLeavesItAlone()
    {
        var world = CreateWorld(speedKmh: 100f, x: -8);
        var breakers = new PursuitBreakers(world);

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            breakers.Step();
        }

        Assert.That(breakers.IsReady(0));
        Assert.That(breakers.Hits(Road), Is.False);
    }

    [Test]
    public void ACollapseDoesNotAllocate()
    {
        var world = CreateWorld(speedKmh: 100f);
        var breakers = new PursuitBreakers(world);
        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
            breakers.Step();
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
        Assert.That(breakers.IsReady(0), Is.False);
    }

    private static GameWorld CreateWorld(float speedKmh, double x = 0)
    {
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(x, 0.5, 0), Quaternion.Identity),
            new Vector3(0f, 0f, -speedKmh / 3.6f));

        return new GameWorld([], [start], [], roadside: PursuitBreakerParts.Create(Rack));
    }
}
