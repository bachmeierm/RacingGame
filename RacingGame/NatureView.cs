using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Nature;

namespace RacingGame;

/// <summary>Shows plants and rocks. Small things are only drawn nearby.</summary>
internal sealed class NatureView
{
    private readonly Renderer renderer;
    private readonly float[] shapeRadii;
    private NatureBatches batches;

    /// <param name="renderer">Receives the shapes and everything that is shown.</param>
    public NatureView(Renderer renderer)
    {
        this.renderer = renderer;
        var kinds = Enum.GetValues<NatureKind>();
        shapeRadii = new float[kinds.Length * PlacedNature.VariantCount];

        foreach (var kind in kinds)
        {
            for (var variant = 0; variant < PlacedNature.VariantCount; variant++)
            {
                var shape = NatureShapes.Create(kind, variant);
                var index = renderer.AddNatureShape(shape.Vertices, shape.Indices);

                if (index != NatureBatches.GetShapeIndex(kind, variant))
                {
                    throw new InvalidOperationException("Something else has added shapes to the renderer.");
                }

                shapeRadii[index] = shape.Vertices.Max(vertex => vertex.Position.Length());
            }
        }

        batches = new NatureBatches([], shapeRadii);
    }

    /// <summary>Replaces everything that is shown. Allocates memory.</summary>
    public void Show(PlacedNature[] objects)
    {
        batches = new NatureBatches(objects, shapeRadii);
        renderer.ShowNature(batches.Instances);
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="scene">Contains the shown plants, or null to show all trees standing.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The batches near the camera relative to it. Only valid until the next call.</returns>
    public ReadOnlySpan<NatureBatch> CreateBatches(
        WorldPosition cameraPosition, GameScene? scene, float interpolationAmount) =>
        batches.Create(cameraPosition, scene?.World, scene?.FirstSmallTree ?? 0, interpolationAmount);
}
