using System.Numerics;
using NUnit.Framework;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Tests.Game;

public sealed class NatureBatchesTests
{
    private const int StepsPerSecond = 240;

    // The third one stands in the way of the car.
    private const int Hit = 2;

    private static readonly PlacedNature[] Plants =
    [
        CreateTree(x: -6, z: -20),
        new PlacedNature(NatureKind.Oak, Variant: 0, new WorldPosition(12, 0, -20), Yaw: 0f, Scale: 1f),
        CreateTree(x: 0, z: -20),
        CreateTree(x: 6, z: -20),
        CreateTree(x: 6, z: -30)
    ];

    private static readonly float[] ShapeRadii =
        [.. Enumerable.Repeat(5f, Enum.GetValues<NatureKind>().Length * PlacedNature.VariantCount)];

    [Test]
    public void AllPlantsStandAtTheirPlaces()
    {
        var batches = new NatureBatches(Plants, ShapeRadii);
        var world = CreateWorld();

        foreach (var shown in (GameWorld?[])[null, world])
        {
            var feet = GetFeet(batches, shown);

            Assert.That(feet, Has.Count.EqualTo(Plants.Length));

            foreach (var plant in Plants)
            {
                var expected = plant.Position - default(WorldPosition);
                Assert.That(feet.Min(foot => (foot - expected).Length()), Is.LessThan(1e-3f));
            }
        }
    }

    [Test]
    public void ATreeThatWasHitFliesAwayAlone()
    {
        var batches = new NatureBatches(Plants, ShapeRadii);
        var world = CreateWorld();

        for (var i = 0; i < 2 * StepsPerSecond; i++)
        {
            world.Step();
        }

        var fragments = world.Fragments.ToArray();
        Assert.That(fragments, Has.Length.EqualTo(1));
        var feet = GetFeet(batches, world);
        Assert.That(feet, Has.Count.EqualTo(Plants.Length));

        for (var i = 0; i < Plants.Length; i++)
        {
            var distance = feet.Min(foot => (foot - (Plants[i].Position - default(WorldPosition))).Length());
            Assert.That(distance, i == Hit ? Is.GreaterThan(3f) : Is.LessThan(1e-3f));
        }

        // The foot is at the lower end of the trunk, wherever that is now.
        var trunk = world.GetInterpolatedFragmentPose(0, 1f);
        var down = Vector3.Transform(-Vector3.UnitY, trunk.Orientation);
        var halfHeight = (float)(Plants[Hit].CreateTrunk().Pose.Position.Y - Plants[Hit].Position.Y);
        var expected = trunk.Position + down * halfHeight - default(WorldPosition);
        Assert.That(feet.Min(foot => (foot - expected).Length()), Is.LessThan(1e-3f));
    }

    [Test]
    public void CreatingBatchesDoesNotAllocate()
    {
        var batches = new NatureBatches(Plants, ShapeRadii);
        var world = CreateWorld();
        batches.Create(default, world, firstTree: 0, interpolationAmount: 1f);
        var allocated = Allocations.StartMeasuring();

        for (var i = 0; i < StepsPerSecond; i++)
        {
            world.Step();
            batches.Create(default, world, firstTree: 0, interpolationAmount: 1f);
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - allocated, Is.Zero);
    }

    /// <returns>Where all plants touch the ground, calculated in the same way as in the shader.</returns>
    private static List<Vector3> GetFeet(NatureBatches batches, GameWorld? world)
    {
        var result = new List<Vector3>();

        foreach (ref readonly var batch in batches.Create(default, world, firstTree: 0, interpolationAmount: 1f))
        {
            foreach (var instance in batches.Instances.Slice((int)batch.FirstInstance, (int)batch.InstanceCount))
            {
                result.Add(batch.Position + Vector3.Transform(instance.Position, batch.Orientation));
            }
        }

        return result;
    }

    private static PlacedNature CreateTree(double x, double z) =>
        new(NatureKind.StreetTree, Variant: 0, new WorldPosition(x, 0, z), Yaw: 0.7f, Scale: 1f);

    private static GameWorld CreateWorld()
    {
        var start = new VehicleStart(
            TestData.CarSettings,
            new Pose(new WorldPosition(0, 0.5, 0), Quaternion.Identity),
            new Vector3(0f, 0f, -20f));

        var trunks = Plants.Where(plant => plant.IsSmallTree).Select(plant => plant.CreateTrunk());

        return new GameWorld([], [start], [], roadside: [.. trunks]);
    }
}
