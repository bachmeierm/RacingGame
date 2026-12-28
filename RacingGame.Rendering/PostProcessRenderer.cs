using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Lets bright things glow and turns the scene into colors that a monitor can show.</summary>
internal sealed class PostProcessRenderer : IDisposable
{
    private const PixelFormat BloomFormat = PixelFormat.Rgba16Float;
    private const int VertexCount = 3;

    // The glow reaches equally far with every quality, because the last level stays the same.
    private const int LastBloomLevel = 6;

    private readonly GraphicsDevice device;
    private readonly PipelineHandle downsamplePipeline;
    private readonly PipelineHandle upsamplePipeline;
    private readonly PipelineHandle toneMappingPipeline;
    private readonly SamplerHandle sampler;

    public PostProcessRenderer(GraphicsDevice device, PixelFormat backBufferFormat)
    {
        this.device = device;

        downsamplePipeline = CreatePipeline("BloomDownsample", BloomFormat, usesAlphaBlending: false);
        upsamplePipeline = CreatePipeline("BloomUpsample", BloomFormat, usesAlphaBlending: true);
        toneMappingPipeline = CreatePipeline("ToneMapping", backBufferFormat, usesAlphaBlending: false);
        sampler = device.CreateSampler(
            new SamplerDescription(TextureFilter.Linear, TextureAddressMode.ClampToEdge), "Post processing");
    }

    /// <summary>Adds passes that draw the final picture to the back buffer.</summary>
    /// <param name="graph">Receives the passes.</param>
    /// <param name="scene">The colors of the scene.</param>
    /// <param name="quality">How sharp the glow is.</param>
    public void AddPasses(RenderGraph graph, GraphTexture scene, GraphicsQuality quality)
    {
        var bloom = AddBloom(graph, scene, quality.GetFirstBloomLevel());

        graph.AddPass(new GraphPass(
            RenderPass.ToneMapping,
            RenderGraph.BackBuffer,
            (CommandList commands, in FrameContent content) => DrawFullscreen(
                commands,
                toneMappingPipeline,
                new ToneMappingConstants(
                    graph.GetTexture(scene).Index,
                    graph.GetTexture(bloom).Index,
                    sampler.Index,
                    content.PostProcessing.Exposure,
                    content.PostProcessing.BloomStrength)))
        {
            ClearColor = Vector4.Zero,
            Reads = [scene, bloom]
        });
    }

    public void Dispose()
    {
        device.Destroy(sampler);
        device.Destroy(toneMappingPipeline);
        device.Destroy(upsamplePipeline);
        device.Destroy(downsamplePipeline);
    }

    private static void DrawFullscreen<T>(CommandList commands, PipelineHandle pipeline, in T constants)
        where T : unmanaged
    {
        commands.BindPipeline(pipeline);
        commands.SetConstants(constants);
        commands.Draw(VertexCount);
    }

    /// <summary>Shrinks the bright parts step by step. On the way back, every level adds a wider glow.</summary>
    private GraphTexture AddBloom(RenderGraph graph, GraphTexture scene, int firstLevel)
    {
        var levels = new GraphTexture[LastBloomLevel - firstLevel + 1];

        for (var i = 0; i < levels.Length; i++)
        {
            levels[i] = graph.AddTexture($"Bloom {i}", BloomFormat, firstLevel + i);
            AddDownsampling(graph, i == 0 ? scene : levels[i - 1], levels[i], isFirst: i == 0);
        }

        for (var i = levels.Length - 1; i > 0; i--)
        {
            AddUpsampling(graph, levels[i], levels[i - 1]);
        }

        return levels[0];
    }

    private void AddDownsampling(RenderGraph graph, GraphTexture source, GraphTexture target, bool isFirst)
    {
        graph.AddPass(new GraphPass(
            RenderPass.Bloom,
            target,
            (CommandList commands, in FrameContent content) => DrawFullscreen(
                commands,
                downsamplePipeline,
                new DownsampleConstants(
                    graph.GetTexture(source).Index,
                    sampler.Index,
                    isFirst ? 1u : 0u,
                    content.PostProcessing.Exposure,
                    content.PostProcessing.BloomThreshold)))
        {
            ClearColor = Vector4.Zero,
            Reads = [source]
        });
    }

    private void AddUpsampling(RenderGraph graph, GraphTexture source, GraphTexture target)
    {
        graph.AddPass(new GraphPass(
            RenderPass.Bloom,
            target,
            (CommandList commands, in FrameContent content) => DrawFullscreen(
                commands,
                upsamplePipeline,
                new UpsampleConstants(
                    graph.GetTexture(source).Index, sampler.Index, content.PostProcessing.BloomSpread)))
        {
            Reads = [source]
        });
    }

    private PipelineHandle CreatePipeline(string shaderName, PixelFormat format, bool usesAlphaBlending) =>
        ShaderLibrary.CreateGraphicsPipeline(
            device,
            shaderName,
            new GraphicsPipelineDescription { ColorFormat = format, UsesAlphaBlending = usesAlphaBlending });

    // The structs must match the shaders with the same name.

    private readonly record struct DownsampleConstants(
        uint Source,
        uint Sampler,
        uint IsFirst,
        float Exposure,
        float Threshold);

    private readonly record struct UpsampleConstants(uint Source, uint Sampler, float Spread);

    private readonly record struct ToneMappingConstants(
        uint Scene,
        uint Bloom,
        uint Sampler,
        float Exposure,
        float BloomStrength);
}
