using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws surfaces of triangles with the same grid as the ground.</summary>
internal sealed class MeshRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly PipelineHandle pipeline = ShaderLibrary.CreateGraphicsPipeline(
        device,
        "Mesh",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    private readonly List<Mesh> meshes = [];

    /// <returns>The number of the mesh.</returns>
    public int Add(ReadOnlySpan<MeshVertex> vertices, ReadOnlySpan<ushort> indices)
    {
        meshes.Add(new Mesh(
            device.CreateBuffer(vertices, "Mesh vertices"),
            device.CreateBuffer(indices, "Mesh indices"),
            (uint)indices.Length));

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
                view.Buffer.Index, view.FirstElement, mesh.Vertices.Index, instance.Position));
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

    private readonly record struct Mesh(BufferHandle Vertices, BufferHandle Indices, uint IndexCount);

    /// <remarks>Must match Mesh.hlsl.</remarks>
    private readonly record struct Constants(uint ViewBuffer, uint ViewIndex, uint VertexBuffer, Vector3 Position);
}
