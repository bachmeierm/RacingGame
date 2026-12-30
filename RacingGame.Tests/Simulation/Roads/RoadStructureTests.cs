using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Tests.Simulation.Roads;

public sealed class RoadStructureTests
{
    private const int GridSize = 151;

    [Test]
    public void BridgeLeavesTheTerrainAsItIs()
    {
        var terrain = CreateTerrain(height: 0f);
        var fitted = TerrainFitting.Fit(terrain, CreateRoad(height: 9, RoadStructure.Bridge));

        Assert.That(GetHeight(fitted, 0), Is.Zero);
        Assert.That(GetHeight(fitted, 100), Is.EqualTo(9f).Within(0.2f), "The ends of the bridge lie on the ground.");
    }

    [Test]
    public void HillContinuesAboveTunnel()
    {
        var terrain = CreateTerrain(height: 20f);
        var road = CreateRoad(height: 5, RoadStructure.Tunnel);
        var fitted = TerrainFitting.Fit(terrain, road);
        var cover = TunnelCover.Create(terrain, fitted, [road])!;
        var world = new PhysicsWorld(
            [], [], [RoadProfile.CreateCollision(road), cover.CreateCollision(terrain)], fitted);

        for (var z = -40; z <= 40; z += 5)
        {
            for (var x = -30f; x <= 30f; x += 1.5f)
            {
                var hasGround = world.TryCastRay(new WorldPosition(x, 30, z), -Vector3.UnitY, 20f, out var hit);
                Assert.That(hasGround, $"Hole at {x}, {z}.");
                Assert.That(hit.Distance, Is.EqualTo(10f).Within(0.05f), $"At {x}, {z}.");
            }

            var inside = new WorldPosition(0, 6, z);
            Assert.That(world.TryCastRay(inside, Vector3.UnitY, 20f, out var ceiling));
            Assert.That(ceiling.Distance, Is.EqualTo(4.6f).Within(0.05f));
            Assert.That(world.TryCastRay(inside, Vector3.UnitX, 20f, out var wall));
            Assert.That(wall.Distance, Is.EqualTo(5f).Within(0.1f));
        }

        Assert.That(world.TryCastRay(new WorldPosition(0, 6, 90), Vector3.UnitY, 40f, out _), Is.False, "Before it.");
    }

    [Test]
    public void PillarsStandBesideOtherRoads()
    {
        var bridge = CreateRoad(height: 9, RoadStructure.Bridge);
        var terrain = CreateTerrain(height: 0f);
        var side = new RoadSide(RoadShoulder.Gravel, 1f, RoadBarrier.None, SlopeWidth: 4f);
        var below = new Road(
        [
            new RoadPoint(-90, 0.2, 0, 10f, 0f, side, side),
            new RoadPoint(90, 0.2, 0, 10f, 0f, side, side)
        ]);
        var pillars = BridgePillars.Create([bridge, below], TerrainFitting.Fit(terrain, bridge));

        Assert.That(pillars, Is.Not.Empty);
        Assert.That(pillars.All(pillar => Math.Abs(pillar.Pose.Position.Z) > 8));
        Assert.That(pillars.All(pillar => pillar.Pose.Position.Y + pillar.HalfSize.Y < 9));
    }

    /// <returns>A straight road along -Z with the structure in its middle part.</returns>
    private static Road CreateRoad(double height, RoadStructure structure)
    {
        var side = new RoadSide(RoadShoulder.Hatched, 1f, RoadBarrier.None, SlopeWidth: 6f);
        var point = new RoadPoint(0, height, 120, 8f, 0f, side, side);

        return new Road(
        [
            point,
            point with { Z = 60, Structure = structure },
            point with { Z = -60 },
            point with { Z = -120 }
        ]);
    }

    private static HeightField CreateTerrain(float height)
    {
        var heights = new float[GridSize * GridSize];
        Array.Fill(heights, height);

        return new HeightField(-150, -150, GridSize, GridSize, heights);
    }

    private static float GetHeight(HeightField terrain, double z)
    {
        Assert.That(terrain.TryGetHeight(0, z, out var height));
        return height;
    }
}
