using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;

namespace RacingGame;

/// <summary>
/// Shows plants and rocks. Neighbors with the same shape form batches, small things are only drawn nearby.
/// </summary>
internal sealed class NatureView
{
    // Smaller batches fit the view better, but there are more of them.
    private const double BatchSize = 96;

    private readonly Renderer renderer;
    private readonly int[] shapes;
    private readonly float[] shapeRadii;

    private Batch[] batches = [];
    private NatureBatch[] visibleBatches = [];

    /// <param name="renderer">Receives the shapes and everything that is shown.</param>
    public NatureView(Renderer renderer)
    {
        this.renderer = renderer;
        var kinds = Enum.GetValues<NatureKind>();
        shapes = new int[kinds.Length * PlacedNature.VariantCount];
        shapeRadii = new float[shapes.Length];

        foreach (var kind in kinds)
        {
            for (var variant = 0; variant < PlacedNature.VariantCount; variant++)
            {
                var shape = NatureShapes.Create(kind, variant);
                var index = GetShapeIndex(kind, variant);
                shapes[index] = renderer.AddNatureShape(shape.Vertices, shape.Indices);
                shapeRadii[index] = shape.Vertices.Max(vertex => vertex.Position.Length());
            }
        }
    }

    /// <summary>Replaces everything that is shown. Allocates memory.</summary>
    public void Show(PlacedNature[] objects)
    {
        var instances = new List<NatureInstance>(objects.Length);

        // Sorted by shape, because the renderer has to switch between them.
        batches =
        [
            .. objects
                .GroupBy(item => (
                    Shape: GetShapeIndex(item.Kind, item.Variant),
                    Column: Math.Floor(item.Position.X / BatchSize),
                    Row: Math.Floor(item.Position.Z / BatchSize)))
                .OrderBy(group => group.Key.Shape)
                .Select(group => CreateBatch(group.Key.Shape, [.. group], instances))
        ];
        visibleBatches = new NatureBatch[batches.Length];
        renderer.ShowNature([.. instances]);
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The batches near the camera relative to it. Only valid until the next call.</returns>
    public ReadOnlySpan<NatureBatch> CreateBatches(WorldPosition cameraPosition)
    {
        var count = 0;

        foreach (ref readonly var batch in batches.AsSpan())
        {
            var position = batch.Origin - cameraPosition;
            var distance = batch.MaxDistance + batch.Radius;

            if (position.LengthSquared() < distance * distance)
            {
                visibleBatches[count++] = new NatureBatch(
                    batch.Shape, batch.FirstInstance, batch.InstanceCount, position, batch.Radius);
            }
        }

        return visibleBatches.AsSpan(0, count);
    }

    private static int GetShapeIndex(NatureKind kind, int variant) => (int)kind * PlacedNature.VariantCount + variant;

    /// <returns>The distance in meters up to which a kind is drawn. Then it is only a few pixels large.</returns>
    private static float GetMaxDistance(NatureKind kind) => kind switch
    {
        NatureKind.Bush or NatureKind.Hedge or NatureKind.Ivy => 220f,
        NatureKind.Rock => 450f,

        // Houses hide them earlier.
        NatureKind.Oak or NatureKind.StreetTree => 600f,
        _ => 1300f
    };

    private Batch CreateBatch(int shapeIndex, PlacedNature[] objects, List<NatureInstance> instances)
    {
        var first = objects[0].Position;
        var origin = first + objects.Aggregate(
            Vector3.Zero, (sum, item) => sum + (item.Position - first) / objects.Length);
        var firstInstance = instances.Count;
        var radius = 0f;

        foreach (ref readonly var item in objects.AsSpan())
        {
            var position = item.Position - origin;
            instances.Add(new NatureInstance(position, item.Yaw, item.Scale));
            radius = MathF.Max(radius, position.Length() + shapeRadii[shapeIndex] * item.Scale);
        }

        return new Batch(
            shapes[shapeIndex],
            (uint)firstInstance,
            (uint)objects.Length,
            origin,
            radius,
            GetMaxDistance(objects[0].Kind));
    }

    private readonly record struct Batch(
        int Shape,
        uint FirstInstance,
        uint InstanceCount,
        WorldPosition Origin,
        float Radius,
        float MaxDistance);
}
