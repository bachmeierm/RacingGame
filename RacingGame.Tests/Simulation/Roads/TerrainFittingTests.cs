using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Tests.Simulation.Roads;

public sealed class TerrainFittingTests
{
    private const int StepsPerSecond = 240;

    [Test]
    public void TerrainLiesJustBelowTheWholeRoad()
    {
        var world = new PhysicsWorld([], [], terrain: TestData.Terrain);

        foreach (var sample in TestData.Road.Samples)
        {
            var left = RoadProfile.GetSurfaceEdge(sample, isLeft: true);
            var right = RoadProfile.GetSurfaceEdge(sample, isLeft: false);

            for (var part = 0f; part <= 1f; part += 0.125f)
            {
                var across = float.Lerp(-left, right, part);
                var surface = sample.Center + sample.Right * across;
                var hasHit = world.TryCastRay(surface + new Vector3(0f, 10f, 0f), -Vector3.UnitY, 20f, out var hit);
                var depth = hit.Distance - 10f;

                // The endless ground at height 0 hides the terrain at the lower end of the road.
                if (surface.Y > 0.5)
                {
                    Assert.That(hasHit);
                    Assert.That(depth, Is.InRange(0.01f, 0.35f), $"At {sample.Distance:F0} m, {across:F1} m across.");
                }
            }
        }
    }

    [Test]
    public void SlopeWidthsDecideHowFarTheTerrainChanges()
    {
        var terrain = new HeightField(-100, -100, 101, 101, new float[101 * 101]);
        var point = new RoadPoint(0, 10, 60, 8f, 0f, CreateSide(4f), CreateSide(40f));
        var fitted = TerrainFitting.Fit(terrain, new Road([point, point with { Z = -60 }]));

        // The road leads along -Z, so the left side is at negative X.
        float GetHeight(float x) => fitted.GetPoint((int)((x + 100f) / HeightField.Spacing), row: 50).Y;

        Assert.That(GetHeight(0f), Is.EqualTo(9.9f).Within(0.05f));
        Assert.That(GetHeight(-14f), Is.Zero);
        Assert.That(GetHeight(14f), Is.GreaterThan(7f));
        Assert.That(GetHeight(28f), Is.InRange(3f, 7f));
        Assert.That(GetHeight(50f), Is.Zero);

        for (var x = 8f; x < 50f; x += HeightField.Spacing)
        {
            Assert.That(GetHeight(x + HeightField.Spacing), Is.InRange(GetHeight(x) - 1f, GetHeight(x) + 0.001f));
        }
    }

    [Test]
    public void TerrainStaysBelowBothEndsOfTheRoad([Values(-20f, 20f)] float terrainHeight)
    {
        var heights = new float[41 * 41];
        Array.Fill(heights, terrainHeight);

        // The next row of the grid is 1.5 m behind both ends.
        var point = new RoadPoint(0, 5, 20.5, 8f, 0f, CreateSide(4f), CreateSide(4f));
        var road = new Road([point, point with { Z = -20.5 }]);
        var world = new PhysicsWorld(
            [], [], terrain: TerrainFitting.Fit(new HeightField(-40, -40, 41, 41, heights), road));

        foreach (var end in new[] { road.Samples[0], road.Samples[^1] })
        {
            for (var across = -4f; across <= 4f; across++)
            {
                var start = end.Center + new Vector3(across, 30f, 0f);
                Assert.That(world.TryCastRay(start, -Vector3.UnitY, 60f, out var hit));
                Assert.That(hit.Distance - 30f, Is.InRange(0.05f, 0.35f));
            }
        }
    }

    [Test]
    public void FittingLeavesTheOriginalAlone()
    {
        var terrain = new HeightField(-20, -20, 21, 21, new float[21 * 21]);
        var point = new RoadPoint(0, 10, 15, 8f, 0f, CreateSide(4f), CreateSide(4f));
        TerrainFitting.Fit(terrain, new Road([point, point with { Z = -15 }]));

        Assert.That(terrain.Heights.ToArray(), Is.All.Zero);
    }

    [Test]
    public void BodySlidesFromTheTerrainOntoTheRoad([Values(5f, 20f)] float speed, [Values(-1f, 1f)] float side)
    {
        var terrain = new HeightField(-100, -100, 101, 101, new float[101 * 101]);
        var point = new RoadPoint(0, 5, 90, 8f, 0f, CreateSide(60f), CreateSide(60f));
        var road = new Road([point, point with { Z = -90 }]);
        var halfSize = new Vector3(0.9f, 0.35f, 2.1f);
        var body = new RigidBody(
            road.Samples[90].GetPose(height: 0f) with { Position = new(6.8 * side, 5.28, 0) },
            halfSize,
            mass: 1300f,
            friction: 0f) { LinearVelocity = new Vector3(-side * speed, 0f, 0f) };
        var world = new PhysicsWorld(
            [], [body], [RoadProfile.CreateCollision(road)], TerrainFitting.Fit(terrain, road));

        for (var i = 0; i < 6f / speed * StepsPerSecond; i++)
        {
            world.Step();
        }

        // The slanted side lifts the body instead of stopping it.
        Assert.That(world.Bodies[0].LinearVelocity.X * -side, Is.GreaterThan(speed * 0.6f));
        Assert.That(MathF.Abs((float)world.Bodies[0].Pose.Position.X), Is.LessThan(4f));
    }

    private static RoadSide CreateSide(float slopeWidth) =>
        new(RoadShoulder.Hatched, ShoulderWidth: 0f, RoadBarrier.None, slopeWidth);
}
