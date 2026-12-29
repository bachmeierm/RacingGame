using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws the bodies and wheels of cars, whose paint and windows mirror sky and lamps.</summary>
internal sealed class CarRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly ScenePipeline pipeline = new(
        device,
        "Car",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    private readonly ScenePipeline glassPipeline = new(
        device,
        "CarGlass",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true, UsesAlphaBlending = true });

    private readonly PipelineHandle depthPipeline = ShaderLibrary.CreateGraphicsPipeline(
        device, "Car", new GraphicsPipelineDescription { UsesDepth = true });

    private readonly List<Shape> shapes = [];

    /// <param name="vertices">The corners.</param>
    /// <param name="indices">Three corners for each triangle.</param>
    /// <param name="glassIndexCount">How many of the last indices belong to windows.</param>
    /// <returns>The number of the shape.</returns>
    public int AddShape(ReadOnlySpan<CarVertex> vertices, ReadOnlySpan<ushort> indices, int glassIndexCount)
    {
        var radius = 0f;

        foreach (ref readonly var vertex in vertices)
        {
            radius = MathF.Max(radius, vertex.Position.Length());
        }

        shapes.Add(new Shape(
            device.CreateBuffer(vertices, "Car vertices"),
            device.CreateBuffer(indices, "Car indices"),
            (uint)(indices.Length - glassIndexCount),
            (uint)glassIndexCount,
            radius));

        return shapes.Count - 1;
    }

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount)
    {
        pipeline.Create(sampleCount);
        glassPipeline.Create(sampleCount);
    }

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
        Draw(commands, view, content, pipeline.GetHandle(view), Part.Solid);

    /// <summary>Draws the windows, which blend with everything that was drawn before.</summary>
    public void DrawGlass(CommandList commands, in GpuView view, in FrameContent content) =>
        Draw(commands, view, content, glassPipeline.GetHandle(view), Part.Glass);

    /// <summary>Draws only depth, for a shadow map.</summary>
    public void DrawDepth(CommandList commands, in GpuView view, in FrameContent content) =>
        Draw(commands, view, content, depthPipeline, Part.Everything);

    public void Dispose()
    {
        foreach (var shape in shapes)
        {
            device.Destroy(shape.Indices);
            device.Destroy(shape.Vertices);
        }

        device.Destroy(depthPipeline);
        glassPipeline.Dispose();
        pipeline.Dispose();
    }

    private void Draw(
        CommandList commands,
        in GpuView view,
        in FrameContent content,
        PipelineHandle boundPipeline,
        Part part)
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
            var (firstIndex, indexCount) = part switch
            {
                Part.Solid => (0u, shape.SolidIndexCount),
                Part.Glass => (shape.SolidIndexCount, shape.GlassIndexCount),
                _ => (0u, shape.SolidIndexCount + shape.GlassIndexCount)
            };

            if (indexCount == 0)
            {
                first = end;
                continue;
            }

            commands.BindIndexBuffer(shape.Indices);
            commands.SetConstants(new Constants(
                view.Buffer,
                view.Index,
                shape.Vertices.Index,
                content.Cars.Buffer.Index,
                content.Cars.FirstElement + (uint)first));
            commands.DrawIndexed(indexCount, (uint)(end - first), firstIndex);
            first = end;
        }
    }

    private bool CanSee(in GpuView view, in CarInstance car)
    {
        var scale = MathF.Max(car.Scale.X, MathF.Max(car.Scale.Y, car.Scale.Z));
        return view.Frustum.CanSee(car.Position, shapes[car.Shape].Radius * scale);
    }

    /// <summary>What to draw of each car.</summary>
    private enum Part
    {
        Solid,
        Glass,
        Everything
    }

    private readonly record struct Shape(
        BufferHandle Vertices,
        BufferHandle Indices,
        uint SolidIndexCount,
        uint GlassIndexCount,
        float Radius);

    /// <remarks>Must match Car.hlsli.</remarks>
    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint VertexBuffer,
        uint InstanceBuffer,
        uint FirstInstance);
}
