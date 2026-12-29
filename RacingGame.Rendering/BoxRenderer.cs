using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws any number of boxes and guardrail beams with one instanced draw per shape.</summary>
internal sealed class BoxRenderer : IDisposable
{
    private const int FaceCount = 6;
    private const int VerticesPerFace = 4;
    private const int IndicesPerFace = 6;

    private readonly GraphicsDevice device;
    private readonly ScenePipeline pipeline;
    private readonly PipelineHandle depthPipeline;
    private readonly Shape box;
    private readonly Shape railBeam;

    public BoxRenderer(GraphicsDevice device, PixelFormat colorFormat)
    {
        this.device = device;

        pipeline = new ScenePipeline(
            device,
            "Box",
            new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });
        depthPipeline = ShaderLibrary.CreateGraphicsPipeline(
            device, "Box", new GraphicsPipelineDescription { UsesDepth = true });

        box = CreateShape(CreateBoxVertices(), "Box");
        railBeam = CreateShape(CreateRailBeamVertices(), "Rail beam");
    }

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    /// <summary>Copies the instances of a frame to the GPU, where several passes draw them.</summary>
    public FrameData<BoxInstance> Upload(ReadOnlySpan<BoxInstance> instances)
    {
        if (instances.IsEmpty)
        {
            return default;
        }

        var result = device.AllocateFrameData<BoxInstance>(instances.Length);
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
        Destroy(railBeam);
        Destroy(box);
        device.Destroy(depthPipeline);
        pipeline.Dispose();
    }

    private void Draw(
        CommandList commands,
        in GpuView view,
        in FrameContent content,
        PipelineHandle boundPipeline)
    {
        commands.BindPipeline(boundPipeline);
        Draw(commands, view, box, content.Boxes);
        Draw(commands, view, railBeam, content.RailBeams);
    }

    private static void Draw(
        CommandList commands,
        in GpuView view,
        in Shape shape,
        in FrameData<BoxInstance> instances)
    {
        if (instances.Elements.IsEmpty)
        {
            return;
        }

        commands.BindIndexBuffer(shape.Indices);
        commands.SetConstants(new Constants(
            view.Buffer,
            view.Index,
            shape.Vertices.Index,
            instances.Buffer.Index,
            instances.FirstElement));
        commands.DrawIndexed(shape.IndexCount, (uint)instances.Elements.Length);
    }

    /// <param name="vertices">Four counterclockwise corners for each side.</param>
    /// <param name="name">The name for debugging.</param>
    private Shape CreateShape(Vertex[] vertices, string name)
    {
        var indices = CreateIndices(vertices.Length / VerticesPerFace);

        return new Shape(
            device.CreateBuffer<Vertex>(vertices, $"{name} vertices"),
            device.CreateBuffer<ushort>(indices, $"{name} indices"),
            (uint)indices.Length);
    }

    private void Destroy(in Shape shape)
    {
        device.Destroy(shape.Indices);
        device.Destroy(shape.Vertices);
    }

    private static Vertex[] CreateBoxVertices()
    {
        ReadOnlySpan<Vector3> normals =
        [
            Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ
        ];

        var result = new Vertex[FaceCount * VerticesPerFace];

        for (var face = 0; face < FaceCount; face++)
        {
            // right x up = normal, so the corners below are counterclockwise when seen from outside.
            var normal = normals[face];
            var up = new Vector3(MathF.Abs(normal.Y), MathF.Abs(normal.Z), MathF.Abs(normal.X));
            var right = Vector3.Cross(up, normal);
            var first = face * VerticesPerFace;

            result[first] = new Vertex(normal - right - up, normal);
            result[first + 1] = new Vertex(normal + right - up, normal);
            result[first + 2] = new Vertex(normal + right + up, normal);
            result[first + 3] = new Vertex(normal - right + up, normal);
        }

        return result;
    }

    /// <summary>Stretches the outline of the beam along Z and closes both ends.</summary>
    private static Vertex[] CreateRailBeamVertices()
    {
        var outline = RailBeamShape.Outline;
        var result = new List<Vertex>();

        for (var i = 0; i < outline.Length; i++)
        {
            var current = outline[i];
            var next = outline[(i + 1) % outline.Length];
            var normal = Vector3.Normalize(new Vector3(current.Y - next.Y, next.X - current.X, 0f));

            result.Add(new Vertex(new Vector3(current, 1f), normal));
            result.Add(new Vertex(new Vector3(next, 1f), normal));
            result.Add(new Vertex(new Vector3(next, -1f), normal));
            result.Add(new Vertex(new Vector3(current, -1f), normal));
        }

        for (var i = 0; i < outline.Length / 2 - 1; i++)
        {
            var (front, nextFront) = (outline[i], outline[i + 1]);
            var (back, nextBack) = (outline[^(i + 1)], outline[^(i + 2)]);

            result.Add(new Vertex(new Vector3(front, 1f), Vector3.UnitZ));
            result.Add(new Vertex(new Vector3(back, 1f), Vector3.UnitZ));
            result.Add(new Vertex(new Vector3(nextBack, 1f), Vector3.UnitZ));
            result.Add(new Vertex(new Vector3(nextFront, 1f), Vector3.UnitZ));

            result.Add(new Vertex(new Vector3(front, -1f), -Vector3.UnitZ));
            result.Add(new Vertex(new Vector3(nextFront, -1f), -Vector3.UnitZ));
            result.Add(new Vertex(new Vector3(nextBack, -1f), -Vector3.UnitZ));
            result.Add(new Vertex(new Vector3(back, -1f), -Vector3.UnitZ));
        }

        return [.. result];
    }

    private static ushort[] CreateIndices(int faceCount)
    {
        ReadOnlySpan<int> corners = [0, 1, 2, 0, 2, 3];
        var result = new ushort[faceCount * IndicesPerFace];

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = (ushort)(i / IndicesPerFace * VerticesPerFace + corners[i % IndicesPerFace]);
        }

        return result;
    }

    private readonly record struct Shape(BufferHandle Vertices, BufferHandle Indices, uint IndexCount);

    // The structs below must match Box.hlsl.

    private readonly record struct Vertex(Vector3 Position, Vector3 Normal);

    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint VertexBuffer,
        uint InstanceBuffer,
        uint FirstInstance);
}
