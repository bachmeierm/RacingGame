using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws surfaces of triangles.</summary>
internal sealed class MeshRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly PipelineHandle pipeline = ShaderLibrary.CreateGraphicsPipeline(
        device,
        "Mesh",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    private readonly List<Mesh> meshes = [];

    /// <returns>The number of the mesh.</returns>
    public int Add(ReadOnlySpan<MeshVertex> vertices, ReadOnlySpan<ushort> indices, bool hasGrid)
    {
        meshes.Add(new Mesh(
            device.CreateBuffer(vertices, "Mesh vertices"),
            device.CreateBuffer(indices, "Mesh indices"),
            (uint)indices.Length,
            hasGrid));

        return meshes.Count - 1;
    }

    public void Draw(CommandList commands, in FrameData<ViewConstants> view, ReadOnlySpan<MeshInstance> instances)
    {
        commands.BindPipeline(pipeline);

        foreach (ref readonly var instance in instances)
        {
            var mesh = meshes[instance.Mesh];

            commands.BindIndexBuffer(mesh.Indices);
            commands.SetConstants(new Constants(
                view.Buffer.Index,
                view.FirstElement,
                mesh.Vertices.Index,
                mesh.HasGrid ? 1u : 0u,
                instance.Position));
            commands.DrawIndexed(mesh.IndexCount);
        }
    }

    public void Dispose()
    {
        foreach (var mesh in meshes)
        {
            device.Destroy(mesh.Indices);
            device.Destroy(mesh.Vertices);
        }

        device.Destroy(pipeline);
    }

    private readonly record struct Mesh(BufferHandle Vertices, BufferHandle Indices, uint IndexCount, bool HasGrid);

    /// <remarks>Must match Mesh.hlsl.</remarks>
    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint VertexBuffer,
        uint HasGrid,
        Vector3 Position);
}
