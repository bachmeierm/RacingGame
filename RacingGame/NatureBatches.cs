using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>
/// Groups neighboring plants with the same shape, because the renderer draws a group at once. A small tree that was
/// knocked over leaves its group and is drawn alone.
/// </summary>
internal sealed class NatureBatches
{
    // Smaller batches fit the view better, but there are more of them.
    private const double BatchSize = 96;

    private const int NoTree = -1;

    private readonly Batch[] batches;
    private readonly NatureInstance[] instances;

    // For each instance the number of its small tree, and for each small tree where to find it.
    private readonly int[] treeNumbers;
    private readonly Tree[] trees;
    private readonly NatureBatch[] visibleBatches;

    /// <param name="objects">All plants and rocks.</param>
    /// <param name="shapeRadii">For each shape the largest distance of a corner from its origin.</param>
    public NatureBatches(ReadOnlySpan<PlacedNature> objects, float[] shapeRadii)
    {
        var plants = new List<Plant>(objects.Length);
        var treeCount = 0;

        foreach (ref readonly var item in objects)
        {
            plants.Add(new Plant(item, item.IsSmallTree ? treeCount++ : NoTree));
        }

        // Sorted by shape, because the renderer has to switch between them.
        var groups = plants
            .GroupBy(plant => (
                Shape: GetShapeIndex(plant.Item.Kind, plant.Item.Variant),
                Column: Math.Floor(plant.Item.Position.X / BatchSize),
                Row: Math.Floor(plant.Item.Position.Z / BatchSize)))
            .OrderBy(group => group.Key.Shape);

        var allBatches = new List<Batch>();
        instances = new NatureInstance[objects.Length];
        treeNumbers = new int[objects.Length];
        trees = new Tree[treeCount];
        var count = 0;

        foreach (var group in groups)
        {
            var batch = CreateBatch(group.Key.Shape, [.. group], count, shapeRadii[group.Key.Shape]);

            foreach (var (item, tree) in group)
            {
                instances[count] = new NatureInstance(item.Position - batch.Origin, item.Yaw, item.Scale);
                treeNumbers[count] = tree;

                if (tree != NoTree)
                {
                    trees[tree] = new Tree(allBatches.Count, count, item.CreateTrunk().Pose);
                }

                count++;
            }

            allBatches.Add(batch);
        }

        batches = [.. allBatches];

        // Each tree that was knocked over splits a batch into two at most.
        visibleBatches = new NatureBatch[batches.Length + treeCount + GameWorld.MaxFragmentCount];
    }

    /// <summary>All plants and rocks, relative to the origin of their batch.</summary>
    public ReadOnlySpan<NatureInstance> Instances => instances;

    /// <returns>The number of the shape for a kind and a variant.</returns>
    public static int GetShapeIndex(NatureKind kind, int variant) => (int)kind * PlacedNature.VariantCount + variant;

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="world">Knows which trees were knocked over, or null if all of them stand.</param>
    /// <param name="firstTree">The index of the first small tree in the roadside of the world.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The batches near the camera relative to it. Only valid until the next call.</returns>
    public ReadOnlySpan<NatureBatch> Create(
        WorldPosition cameraPosition, GameWorld? world, int firstTree, float interpolationAmount)
    {
        var count = 0;

        foreach (ref readonly var batch in batches.AsSpan())
        {
            var position = batch.Origin - cameraPosition;
            var distance = batch.MaxDistance + batch.Radius;

            if (position.LengthSquared() < distance * distance)
            {
                AddStanding(batch, position, world, firstTree, ref count);
            }
        }

        if (world != null)
        {
            AddFalling(cameraPosition, world, firstTree, interpolationAmount, ref count);
        }

        return visibleBatches.AsSpan(0, count);
    }

    /// <returns>The distance in meters up to which a kind is drawn. Then it is only a few pixels large.</returns>
    private static float GetMaxDistance(NatureKind kind) => kind switch
    {
        NatureKind.Bush or NatureKind.Hedge or NatureKind.Ivy => 220f,
        NatureKind.Rock => 450f,

        // Houses hide them earlier.
        NatureKind.Oak or NatureKind.StreetTree => 600f,
        _ => 1300f
    };

    private static Batch CreateBatch(int shape, Plant[] plants, int firstInstance, float shapeRadius)
    {
        var first = plants[0].Item.Position;
        var origin = first + plants.Aggregate(
            Vector3.Zero, (sum, plant) => sum + (plant.Item.Position - first) / plants.Length);
        var radius = plants.Max(plant => (plant.Item.Position - origin).Length() + shapeRadius * plant.Item.Scale);

        return new Batch(
            shape,
            firstInstance,
            plants.Length,
            Array.Exists(plants, plant => plant.Tree != NoTree),
            origin,
            radius,
            GetMaxDistance(plants[0].Item.Kind));
    }

    /// <summary>Adds the rows of instances between the trees that were knocked over.</summary>
    private void AddStanding(in Batch batch, Vector3 position, GameWorld? world, int firstTree, ref int count)
    {
        var start = batch.FirstInstance;
        var end = batch.FirstInstance + batch.InstanceCount;

        for (var i = start; world != null && batch.HasSmallTrees && i < end; i++)
        {
            if (treeNumbers[i] != NoTree && world.IsKnockedOver(firstTree + treeNumbers[i]))
            {
                Add(batch, start, i, position, Quaternion.Identity, ref count);
                start = i + 1;
            }
        }

        Add(batch, start, end, position, Quaternion.Identity, ref count);
    }

    private void AddFalling(
        WorldPosition cameraPosition, GameWorld world, int firstTree, float interpolationAmount, ref int count)
    {
        for (var i = 0; i < world.Fragments.Length; i++)
        {
            ref readonly var fragment = ref world.Fragments[i];

            if (fragment.Kind != FragmentKind.RoadsideObject ||
                world.Roadside[fragment.Index].Kind != RoadsideKind.SmallTree)
            {
                continue;
            }

            // Moves the whole batch as if it were tied to the tree, and draws only this one of it.
            ref readonly var tree = ref trees[fragment.Index - firstTree];
            ref readonly var batch = ref batches[tree.Batch];
            var pose = world.GetInterpolatedFragmentPose(i, interpolationAmount);
            var turn = pose.Orientation * Quaternion.Conjugate(tree.Standing.Orientation);
            var origin = pose.Position + Vector3.Transform(batch.Origin - tree.Standing.Position, turn);
            Add(batch, tree.Instance, tree.Instance + 1, origin - cameraPosition, turn, ref count);
        }
    }

    private void Add(in Batch batch, int start, int end, Vector3 position, Quaternion orientation, ref int count)
    {
        if (end > start)
        {
            visibleBatches[count++] = new NatureBatch(
                batch.Shape, (uint)start, (uint)(end - start), position, orientation, batch.Radius);
        }
    }

    /// <param name="Item">What it is and where.</param>
    /// <param name="Tree">The number of the small tree or <see cref="NoTree"/>.</param>
    private readonly record struct Plant(PlacedNature Item, int Tree);

    /// <param name="Batch">The batch that contains it.</param>
    /// <param name="Instance">Its instance.</param>
    /// <param name="Standing">The pose of its trunk before a car hits it.</param>
    private readonly record struct Tree(int Batch, int Instance, Pose Standing);

    private readonly record struct Batch(
        int Shape,
        int FirstInstance,
        int InstanceCount,
        bool HasSmallTrees,
        WorldPosition Origin,
        float Radius,
        float MaxDistance);
}
