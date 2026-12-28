using System.Numerics;
using NUnit.Framework;
using RacingGame.Editor;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Tests.Editor;

public sealed class TerrainBrushTests
{
    private static readonly WorldPosition Center = new(3.3, 0, -7.1);

    [TestCase(true)]
    [TestCase(false)]
    public void OnlyTheCircleChanges(bool raises)
    {
        var tool = raises ? TerrainTool.Raise : TerrainTool.Lower;
        var expected = raises ? 6f : -4f;
        var terrain = CreateTerrain(_ => 1f);
        var changed = TerrainBrush.Apply(terrain, tool, Center, radius: 12f, amount: 5f);

        Assert.That(GetHeight(changed, Center), Is.EqualTo(expected).Within(0.5f));
        Assert.That(GetHeight(changed, Center + new Vector3(0f, 0f, 14.5f)), Is.EqualTo(1f));
        Assert.That(GetHeight(terrain, Center), Is.EqualTo(1f), "The original must stay as it is.");
    }

    [Test]
    public void SmoothingRemovesNoiseButKeepsSlopes()
    {
        var random = new Random(1);
        var rough = CreateTerrain(point => point.X * 0.5f + random.NextSingle());
        var slope = CreateTerrain(point => point.X * 0.5f);
        var smooth = rough;

        for (var i = 0; i < 20; i++)
        {
            smooth = TerrainBrush.Apply(smooth, TerrainTool.Smooth, Center, radius: 30f, amount: 1f);
            slope = TerrainBrush.Apply(slope, TerrainTool.Smooth, Center, radius: 30f, amount: 1f);
        }

        Assert.That(GetRoughness(smooth), Is.LessThan(GetRoughness(rough) * 0.2f));
        Assert.That(
            GetHeight(slope, Center), Is.EqualTo(GetHeight(CreateTerrain(p => p.X * 0.5f), Center)).Within(0.01f));
    }

    [Test]
    public void TheEdgeOfTheTerrainIsNoProblem()
    {
        var terrain = CreateTerrain(_ => 0f);

        foreach (var x in (double[])[-1000, -100, 100, 1000])
        {
            foreach (var tool in Enum.GetValues<TerrainTool>())
            {
                Assert.That(
                    () => TerrainBrush.Apply(terrain, tool, new WorldPosition(x, 0, x), 20f, 1f), Throws.Nothing);
            }
        }
    }

    [Test]
    public void HeightsMatchThePhysics()
    {
        var random = new Random(2);
        var terrain = CreateTerrain(_ => 5f + random.NextSingle() * 4f);
        var world = new PhysicsWorld([], [], terrain: terrain);

        for (var i = 0; i < 200; i++)
        {
            var position = new WorldPosition(random.NextDouble() * 198 - 99, 50, random.NextDouble() * 198 - 99);

            Assert.That(world.TryCastRay(position, -Vector3.UnitY, 100f, out var hit));
            Assert.That(GetHeight(terrain, position), Is.EqualTo(50f - hit.Distance).Within(0.001f));
        }
    }

    [Test]
    public void RaysHitTheVisibleTerrain()
    {
        var terrain = CreateTerrain(point => 10f + 4f * MathF.Sin(point.X * 0.1f));
        var world = new PhysicsWorld([], [], terrain: terrain);
        var random = new Random(3);

        for (var i = 0; i < 100; i++)
        {
            var origin = new WorldPosition(0, 40, 0);
            var direction = Vector3.Normalize(
                new Vector3(random.NextSingle() - 0.5f, -0.6f, random.NextSingle() - 0.5f));

            Assert.That(new MouseRay(origin, direction).TryHitTerrain(terrain, out var hit));
            Assert.That(world.TryCastRay(origin, direction, 200f, out var expected));
            Assert.That((hit - origin).Length(), Is.EqualTo(expected.Distance).Within(0.01f));
        }

        Assert.That(new MouseRay(new WorldPosition(0, 40, 0), Vector3.UnitY).TryHitTerrain(terrain, out _), Is.False);
    }

    private static HeightField CreateTerrain(Func<Vector2, float> getHeight)
    {
        var heights = new float[101 * 101];

        for (var i = 0; i < heights.Length; i++)
        {
            heights[i] = getHeight(new Vector2(i % 101, i / 101) * HeightField.Spacing);
        }

        return new HeightField(-100, -100, 101, 101, heights);
    }

    private static float GetHeight(HeightField terrain, WorldPosition position)
    {
        Assert.That(TerrainBrush.TryGetHeight(terrain, position.X, position.Z, out var height));
        return height;
    }

    /// <returns>The average step between neighbors around the center that is not part of the slope.</returns>
    private static float GetRoughness(HeightField terrain)
    {
        var sum = 0f;

        for (var column = 47; column < 55; column++)
        {
            sum += MathF.Abs(terrain.GetPoint(column + 1, 46).Y - terrain.GetPoint(column, 46).Y - 1f);
        }

        return sum;
    }
}
