using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws surfaces of triangles.</summary>
internal sealed class MeshRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly ScenePipeline pipeline = new(
        device,
        "Mesh",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    // Removed meshes leave an empty place, so that the numbers of the others stay valid.
    private readonly List<Mesh> meshes = [];
    private readonly Stack<int> freePlaces = [];

    /// <returns>The number of the mesh.</returns>
    public int Add(ReadOnlySpan<MeshVertex> vertices, ReadOnlySpan<ushort> indices, bool hasGrid)
    {
        var mesh = new Mesh(
            device.CreateBuffer(vertices, "Mesh vertices"),
            device.CreateBuffer(indices, "Mesh indices"),
            (uint)indices.Length,
            hasGrid);

        if (freePlaces.TryPop(out var place))
        {
            meshes[place] = mesh;
            return place;
        }

        meshes.Add(mesh);
        return meshes.Count - 1;
    }

    public void Remove(int place)
    {
        Destroy(meshes[place]);
        meshes[place] = default;
        freePlaces.Push(place);
    }

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    public void Draw(CommandList commands, in FrameData<ViewConstants> view, ReadOnlySpan<MeshInstance> instances)
    {
        commands.BindPipeline(pipeline.Handle);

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
            if (mesh != default)
            {
                Destroy(mesh);
            }
        }

        pipeline.Dispose();
    }

    private void Destroy(in Mesh mesh)
    {
        device.Destroy(mesh.Indices);
        device.Destroy(mesh.Vertices);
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
