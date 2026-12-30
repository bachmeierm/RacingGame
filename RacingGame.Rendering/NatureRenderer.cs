using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>
/// Draws thousands of plants and rocks with few shapes. They stay on the GPU, a frame only selects the visible batches.
/// </summary>
internal sealed class NatureRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly ScenePipeline pipeline = new(
        device,
        "Nature",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    private readonly PipelineHandle depthPipeline = ShaderLibrary.CreateGraphicsPipeline(
        device, "Nature", new GraphicsPipelineDescription { UsesDepth = true });

    private readonly List<Shape> shapes = [];
    private BufferHandle instances;

    /// <returns>The number of the shape.</returns>
    public int AddShape(ReadOnlySpan<MeshVertex> vertices, ReadOnlySpan<ushort> indices)
    {
        shapes.Add(new Shape(
            device.CreateBuffer(vertices, "Nature vertices"),
            device.CreateBuffer(indices, "Nature indices"),
            (uint)indices.Length));

        return shapes.Count - 1;
    }

    /// <summary>Replaces all plants and rocks.</summary>
    public void SetInstances(ReadOnlySpan<NatureInstance> values)
    {
        DestroyInstances();
        instances = values.IsEmpty ? default : device.CreateBuffer(values, "Nature instances");
    }

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    public void Draw(CommandList commands, in GpuView view, ReadOnlySpan<NatureBatch> batches) =>
        Draw(commands, view, batches, pipeline.Handle);

    /// <summary>Draws only depth, for a shadow map.</summary>
    public void DrawDepth(CommandList commands, in GpuView view, ReadOnlySpan<NatureBatch> batches) =>
        Draw(commands, view, batches, depthPipeline);

    public void Dispose()
    {
        foreach (var shape in shapes)
        {
            device.Destroy(shape.Indices);
            device.Destroy(shape.Vertices);
        }

        DestroyInstances();
        device.Destroy(depthPipeline);
        pipeline.Dispose();
    }

    private void DestroyInstances()
    {
        if (instances != default)
        {
            device.Destroy(instances);
        }
    }

    private void Draw(
        CommandList commands,
        in GpuView view,
        ReadOnlySpan<NatureBatch> batches,
        PipelineHandle boundPipeline)
    {
        const int noShape = -1;

        commands.BindPipeline(boundPipeline);
        var boundShape = noShape;

        foreach (ref readonly var batch in batches)
        {
            if (!view.Frustum.CanSee(batch.Position, batch.Radius))
            {
                continue;
            }

            var shape = shapes[batch.Shape];

            if (boundShape != batch.Shape)
            {
                commands.BindIndexBuffer(shape.Indices);
                boundShape = batch.Shape;
            }

            commands.SetConstants(new Constants(
                view.Buffer,
                view.Index,
                shape.Vertices.Index,
                instances.Index,
                batch.FirstInstance,
                batch.Position,
                batch.Orientation));
            commands.DrawIndexed(shape.IndexCount, batch.InstanceCount);
        }
    }

    private readonly record struct Shape(BufferHandle Vertices, BufferHandle Indices, uint IndexCount);

    /// <remarks>Must match Nature.hlsl.</remarks>
    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint VertexBuffer,
        uint InstanceBuffer,
        uint FirstInstance,
        Vector3 Position,
        Quaternion Orientation);
}
