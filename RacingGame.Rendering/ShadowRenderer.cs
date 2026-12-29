using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws what the moon and the first lamp of the scene see. What they do not see is in their shadow.</summary>
internal sealed class ShadowRenderer(
    GraphicsDevice device,
    BoxRenderer boxRenderer,
    CarRenderer carRenderer,
    MeshRenderer<MeshVertex> meshRenderer,
    MeshRenderer<StreetVertex> streetRenderer,
    MeshRenderer<BuildingVertex> buildingRenderer,
    NatureRenderer natureRenderer) : IDisposable
{
    // The map of the lamp comes after those of the moon.
    private const int MapCount = ShadowProjection.MoonMapCount + 1;

    // Nearly the whole terrain is in this map, but a texel is larger than the distance between two of its points.
    private const int FarMoonMap = ShadowProjection.MoonMapCount - 1;

    private readonly SamplerHandle sampler = device.CreateSampler(
        new SamplerDescription(TextureFilter.Linear, TextureAddressMode.ClampToEdge) { ComparesDepth = true },
        "Shadows");

    private readonly GpuView[] views = new GpuView[MapCount];
    private GraphTexture[] textures = [];
    private int texelsPerSide;

    public uint Sampler => sampler.Index;

    /// <summary>Adds the passes that draw the maps.</summary>
    /// <returns>The maps that the scene reads.</returns>
    public GraphTexture[] AddPasses(RenderGraph graph, GraphicsQuality quality)
    {
        texelsPerSide = quality.GetShadowMapSize();
        textures = new GraphTexture[MapCount];

        for (var i = 0; i < MapCount; i++)
        {
            var map = i;
            textures[i] = graph.AddDepthTexture($"Shadow map {i}", (uint)texelsPerSide);
            graph.AddPass(new GraphPass(
                RenderPass.Shadows,
                ColorTarget: null,
                (CommandList commands, in FrameContent content) => DrawMap(commands, content, map))
            {
                DepthTarget = textures[i]
            });
        }

        return textures;
    }

    /// <summary>Must be called in every frame before the passes.</summary>
    /// <param name="graph">Owns the maps.</param>
    /// <param name="scene">The camera and the lamps.</param>
    /// <param name="aspectRatio">The width of the picture divided by its height.</param>
    /// <param name="moonDirection">The normalized direction to the moon.</param>
    /// <returns>The maps of the moon and then the one of the lamp.</returns>
    public FrameData<ShadowMap> PrepareFrame(
        RenderGraph graph,
        in SceneContent scene,
        float aspectRatio,
        Vector3 moonDirection)
    {
        var maps = device.AllocateFrameData<ShadowMap>(MapCount);
        var constants = device.AllocateFrameData<ViewConstants>(MapCount);

        for (var i = 0; i < MapCount; i++)
        {
            var texelSize = 0f;
            var matrix = Matrix4x4.Identity;

            if (i < ShadowProjection.MoonMapCount)
            {
                matrix = ShadowProjection.CreateForMoon(
                    scene.Camera, aspectRatio, moonDirection, i, texelsPerSide, out texelSize);
            }
            else if (!scene.Lights.IsEmpty)
            {
                matrix = ShadowProjection.CreateForLight(scene.Lights[0], texelsPerSide, out texelSize);
            }

            var frustum = i < ShadowProjection.MoonMapCount || scene.Lights.IsEmpty
                ? new Frustum(matrix)
                : new Frustum(matrix, scene.Lights[0]);
            maps.Elements[i] = new ShadowMap(matrix, graph.GetTexture(textures[i]).Index, texelsPerSide, texelSize);
            constants.Elements[i] = new ViewConstants { ViewProjection = matrix };
            views[i] = new GpuView(constants.Buffer.Index, constants.FirstElement + (uint)i, frustum);
        }

        return maps;
    }

    public void Dispose() => device.Destroy(sampler);

    private void DrawMap(CommandList commands, in FrameContent content, int map)
    {
        if (map == ShadowProjection.MoonMapCount && content.Scene.Lights.IsEmpty)
        {
            return;
        }

        boxRenderer.DrawDepth(commands, views[map], content);

        // A car would be smaller than a few texels there.
        if (map != FarMoonMap)
        {
            carRenderer.DrawDepth(commands, views[map], content);
        }

        meshRenderer.DrawDepth(commands, views[map], content.Scene.Meshes, isCoarse: map == FarMoonMap);
        streetRenderer.DrawDepth(commands, views[map], content.Scene.Streets);
        buildingRenderer.DrawDepth(commands, views[map], content.Scene.Buildings);
        natureRenderer.DrawDepth(commands, views[map], content.Scene.Nature);
    }
}
