using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws the bodies and wheels of cars, whose paint and windows mirror sky and lamps.</summary>
internal sealed class CarRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly ScenePipeline pipeline = new(
        device,
        "Car",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    private readonly PipelineHandle depthPipeline = ShaderLibrary.CreateGraphicsPipeline(
        device, "Car", new GraphicsPipelineDescription { UsesDepth = true });

    private readonly List<Shape> shapes = [];

    /// <returns>The number of the shape.</returns>
    public int AddShape(ReadOnlySpan<CarVertex> vertices, ReadOnlySpan<ushort> indices)
    {
        var radius = 0f;

        foreach (ref readonly var vertex in vertices)
        {
            radius = MathF.Max(radius, vertex.Position.Length());
        }

        shapes.Add(new Shape(
            device.CreateBuffer(vertices, "Car vertices"),
            device.CreateBuffer(indices, "Car indices"),
            (uint)indices.Length,
            radius));

        return shapes.Count - 1;
    }

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    /// <summary>Copies the instances of a frame to the GPU, where several passes draw them.</summary>
    public FrameData<CarInstance> Upload(ReadOnlySpan<CarInstance> instances)
    {
        if (instances.IsEmpty)
        {
            return default;
        }

        var result = device.AllocateFrameData<CarInstance>(instances.Length);
        instances.CopyTo(result.Elements);

        return result;
    }

    public void Draw(CommandList commands, in GpuView view, in FrameContent content) =>
        Draw(commands, view, content, pipeline.GetHandle(view));

    /// <summary>Draws only depth, for a shadow map.</summary>
    public void DrawDepth(CommandList commands, in GpuView view, in FrameContent content) =>
        Draw(commands, view, content, depthPipeline);

    public void Dispose()
    {
        foreach (var shape in shapes)
        {
            device.Destroy(shape.Indices);
            device.Destroy(shape.Vertices);
        }

        device.Destroy(depthPipeline);
        pipeline.Dispose();
    }

    private void Draw(
        CommandList commands,
        in GpuView view,
        in FrameContent content,
        PipelineHandle boundPipeline)
    {
        // Not the uploaded copy, because reading that memory is slow.
        var cars = content.Scene.Cars;
        commands.BindPipeline(boundPipeline);

        for (var first = 0; first < cars.Length;)
        {
            var end = first;

            // Visible neighbors with the same shape need a single draw.
            while (end < cars.Length && cars[end].Shape == cars[first].Shape && CanSee(view, cars[end]))
            {
                end++;
            }

            if (end == first)
            {
                first++;
                continue;
            }

            var shape = shapes[cars[first].Shape];
            commands.BindIndexBuffer(shape.Indices);
            commands.SetConstants(new Constants(
                view.Buffer,
                view.Index,
                shape.Vertices.Index,
                content.Cars.Buffer.Index,
                content.Cars.FirstElement + (uint)first));
            commands.DrawIndexed(shape.IndexCount, (uint)(end - first));
            first = end;
        }
    }

    private bool CanSee(in GpuView view, in CarInstance car)
    {
        var scale = MathF.Max(car.Scale.X, MathF.Max(car.Scale.Y, car.Scale.Z));
        return view.Frustum.CanSee(car.Position, shapes[car.Shape].Radius * scale);
    }

    private readonly record struct Shape(
        BufferHandle Vertices,
        BufferHandle Indices,
        uint IndexCount,
        float Radius);

    /// <remarks>Must match Car.hlsl.</remarks>
    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint VertexBuffer,
        uint InstanceBuffer,
        uint FirstInstance);
}
