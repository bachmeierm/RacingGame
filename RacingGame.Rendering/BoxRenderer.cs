using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws any number of boxes with one instanced draw.</summary>
internal sealed class BoxRenderer : IDisposable
{
    private const int FaceCount = 6;
    private const int VerticesPerFace = 4;
    private const int IndicesPerFace = 6;

    private readonly GraphicsDevice device;
    private readonly ScenePipeline pipeline;
    private readonly PipelineHandle depthPipeline;
    private readonly BufferHandle vertices;
    private readonly BufferHandle indices;

    public BoxRenderer(GraphicsDevice device, PixelFormat colorFormat)
    {
        this.device = device;

        pipeline = new ScenePipeline(
            device,
            "Box",
            new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });
        depthPipeline = ShaderLibrary.CreateGraphicsPipeline(
            device, "Box", new GraphicsPipelineDescription { UsesDepth = true });

        vertices = device.CreateBuffer<Vertex>(CreateVertices(), "Box vertices");
        indices = device.CreateBuffer<ushort>(CreateIndices(), "Box indices");
    }

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    /// <summary>Copies the boxes of a frame to the GPU, where several passes draw them.</summary>
    public FrameData<BoxInstance> Upload(ReadOnlySpan<BoxInstance> boxes)
    {
        if (boxes.IsEmpty)
        {
            return default;
        }

        var instances = device.AllocateFrameData<BoxInstance>(boxes.Length);
        boxes.CopyTo(instances.Elements);

        return instances;
    }

    public void Draw(CommandList commands, in GpuView view, in FrameData<BoxInstance> boxes) =>
        Draw(commands, view, boxes, pipeline.Handle);

    /// <summary>Draws only depth, for a shadow map.</summary>
    public void DrawDepth(CommandList commands, in GpuView view, in FrameData<BoxInstance> boxes) =>
        Draw(commands, view, boxes, depthPipeline);

    public void Dispose()
    {
        device.Destroy(indices);
        device.Destroy(vertices);
        device.Destroy(depthPipeline);
        pipeline.Dispose();
    }

    private void Draw(
        CommandList commands,
        in GpuView view,
        in FrameData<BoxInstance> instances,
        PipelineHandle boundPipeline)
    {
        if (instances.Elements.IsEmpty)
        {
            return;
        }

        commands.BindPipeline(boundPipeline);
        commands.BindIndexBuffer(indices);
        commands.SetConstants(new Constants(
            view.Buffer,
            view.Index,
            vertices.Index,
            instances.Buffer.Index,
            instances.FirstElement));
        commands.DrawIndexed(FaceCount * IndicesPerFace, (uint)instances.Elements.Length);
    }

    private static Vertex[] CreateVertices()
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

    private static ushort[] CreateIndices()
    {
        ReadOnlySpan<int> corners = [0, 1, 2, 0, 2, 3];
        var result = new ushort[FaceCount * IndicesPerFace];

        for (var i = 0; i < result.Length; i++)
        {
            result[i] = (ushort)(i / IndicesPerFace * VerticesPerFace + corners[i % IndicesPerFace]);
        }

        return result;
    }

    // The structs must match Box.hlsl.

    private readonly record struct Vertex(Vector3 Position, Vector3 Normal);

    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint VertexBuffer,
        uint InstanceBuffer,
        uint FirstInstance);
}
