using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Streets;

namespace RacingGame.Tests.Game;

public sealed class WetGroundTests
{
    private const float FrameTime = 1f / 60f;

    // Rises by 10 m on 200 m.
    private readonly StreetNetwork streets = new(new StreetPlan(
        [new StreetPoint(0, 0, 0), new StreetPoint(0, 10, -200)], [new StreetLine(0, 1, 10f, 2f, [])], []));

    [Test]
    public void TheSurfaceFollowsTheStreetWithoutJumps()
    {
        var ground = new WetGround();
        Plane? previous = null;

        for (var z = -10.0; z > -190; z -= 0.6)
        {
            var road = streets.Streets[0].Road;
            var sample = road.Samples[road.FindClosestSample(new WorldPosition(0, 5, z))];
            var plane = ground.Update(streets, sample.Center + Vector3.UnitY * 2f, FrameTime);

            Assert.That(plane, Is.Not.Null);
            Assert.That(plane!.Value.D, Is.EqualTo(2f).Within(0.6f));
            Assert.That(previous == null || Vector3.Distance(previous.Value.Normal, plane.Value.Normal) < 0.01f);
            previous = plane;
        }

        // The middle of the street is steeper than its ends.
        Assert.That(previous!.Value.Normal.Z, Is.GreaterThan(0f));
    }

    [Test]
    public void ThereIsNoneFarAwayFromTheStreets()
    {
        var ground = new WetGround();

        Assert.That(ground.Update(streets, new WorldPosition(400, 2, 0), FrameTime), Is.Null);
        Assert.That(ground.Update(streets: null, default, FrameTime), Is.Null);
    }

    [Test]
    public void FollowingTheStreetDoesNotAllocate()
    {
        var ground = new WetGround();
        ground.Update(streets, new WorldPosition(0, 2, -10), FrameTime);

        var before = Allocations.StartMeasuring();

        for (var i = 0; i < 100; i++)
        {
            ground.Update(streets, new WorldPosition(0, 2, -i), FrameTime);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
    }
}
