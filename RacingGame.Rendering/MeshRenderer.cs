using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws surfaces of triangles that never move.</summary>
/// <param name="device">Owns the meshes.</param>
/// <param name="colorFormat">The format of the picture.</param>
/// <param name="shaderName">The shader for this kind of corners. Its position is invariant if it hides first.</param>
/// <param name="hidesFirst">
/// Draws the depth of all meshes before their colors. This is worth it if they hide each other and their colors cost
/// more than their triangles.
/// </param>
internal sealed class MeshRenderer<TVertex>(
    GraphicsDevice device, PixelFormat colorFormat, string shaderName, bool hidesFirst = false) : IDisposable
    where TVertex : unmanaged, IMeshVertex
{
    private readonly ScenePipeline pipeline = new(
        device,
        shaderName,
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    private readonly ScenePipeline? hidingPipeline = hidesFirst
        ? new ScenePipeline(
            device,
            shaderName,
            new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true, KeepsColor = true })
        : null;

    // The meshes of guardrails are only visible from one side, but block the light from both.
    private readonly PipelineHandle depthPipeline = ShaderLibrary.CreateGraphicsPipeline(
        device, shaderName, new GraphicsPipelineDescription { UsesDepth = true, IsDoubleSided = true });

    // Removed meshes leave an empty place, so that the numbers of the others stay valid.
    private readonly List<Mesh> meshes = [];
    private readonly Stack<int> freePlaces = [];

    /// <param name="vertices">The corners.</param>
    /// <param name="indices">Three corners for each triangle, counterclockwise when seen from the front.</param>
    /// <param name="hasGrid">Draws the grid of the ground on top of the colors.</param>
    /// <param name="coarseIndices">Fewer triangles for the shadows of distant things, or none if there are few.</param>
    /// <returns>The number of the mesh.</returns>
    public int Add(
        ReadOnlySpan<TVertex> vertices,
        ReadOnlySpan<ushort> indices,
        bool hasGrid,
        ReadOnlySpan<ushort> coarseIndices = default)
    {
        var mesh = new Mesh(
            device.CreateBuffer(vertices, $"{shaderName} vertices"),
            device.CreateBuffer(indices, $"{shaderName} indices"),
            (uint)indices.Length,
            coarseIndices.IsEmpty ? default : device.CreateBuffer(coarseIndices, $"{shaderName} coarse indices"),
            (uint)coarseIndices.Length,
            hasGrid,
            GetBounds(vertices));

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
    public void CreatePipeline(SampleCount sampleCount)
    {
        pipeline.Create(sampleCount);
        hidingPipeline?.Create(sampleCount);
    }

    public void Draw(CommandList commands, in GpuView view, ReadOnlySpan<MeshInstance> instances)
    {
        if (hidingPipeline != null)
        {
            Draw(commands, view, instances, hidingPipeline.GetHandle(view), isCoarse: false);
        }

        Draw(commands, view, instances, pipeline.GetHandle(view), isCoarse: false);
    }

    /// <summary>Draws only depth, for a shadow map.</summary>
    /// <param name="commands">Receives the draws.</param>
    /// <param name="view">What the light sees.</param>
    /// <param name="instances">The meshes.</param>
    /// <param name="isCoarse">Whether the map is so coarse that fewer triangles look the same.</param>
    public void DrawDepth(
        CommandList commands, in GpuView view, ReadOnlySpan<MeshInstance> instances, bool isCoarse = false) =>
        Draw(commands, view, instances, depthPipeline, isCoarse);

    public void Dispose()
    {
        foreach (var mesh in meshes)
        {
            if (mesh != default)
            {
                Destroy(mesh);
            }
        }

        device.Destroy(depthPipeline);
        hidingPipeline?.Dispose();
        pipeline.Dispose();
    }

    /// <returns>A sphere around all vertices, not necessarily the smallest.</returns>
    private static Sphere GetBounds(ReadOnlySpan<TVertex> vertices)
    {
        var minimum = new Vector3(float.PositiveInfinity);
        var maximum = new Vector3(float.NegativeInfinity);

        foreach (ref readonly var vertex in vertices)
        {
            minimum = Vector3.Min(minimum, vertex.Position);
            maximum = Vector3.Max(maximum, vertex.Position);
        }

        return new Sphere((minimum + maximum) / 2f, Vector3.Distance(minimum, maximum) / 2f);
    }

    private void Draw(
        CommandList commands,
        in GpuView view,
        ReadOnlySpan<MeshInstance> instances,
        PipelineHandle boundPipeline,
        bool isCoarse)
    {
        commands.BindPipeline(boundPipeline);

        foreach (ref readonly var instance in instances)
        {
            var mesh = meshes[instance.Mesh];

            if (!view.Frustum.CanSee(instance.Position + mesh.Bounds.Center, mesh.Bounds.Radius))
            {
                continue;
            }

            var usesCoarse = isCoarse && mesh.CoarseIndexCount > 0;
            commands.BindIndexBuffer(usesCoarse ? mesh.CoarseIndices : mesh.Indices);
            commands.SetConstants(new Constants(
                view.Buffer,
                view.Index,
                mesh.Vertices.Index,
                mesh.HasGrid ? 1u : 0u,
                instance.Position));
            commands.DrawIndexed(usesCoarse ? mesh.CoarseIndexCount : mesh.IndexCount);
        }
    }

    private void Destroy(in Mesh mesh)
    {
        if (mesh.CoarseIndexCount > 0)
        {
            device.Destroy(mesh.CoarseIndices);
        }

        device.Destroy(mesh.Indices);
        device.Destroy(mesh.Vertices);
    }

    private readonly record struct Sphere(Vector3 Center, float Radius);

    private readonly record struct Mesh(
        BufferHandle Vertices,
        BufferHandle Indices,
        uint IndexCount,
        BufferHandle CoarseIndices,
        uint CoarseIndexCount,
        bool HasGrid,
        Sphere Bounds);

    /// <remarks>Must match Mesh.hlsl, Street.hlsl and Building.hlsl.</remarks>
    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint VertexBuffer,
        uint HasGrid,
        Vector3 Position);
}
