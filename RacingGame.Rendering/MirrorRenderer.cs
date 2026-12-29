using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Creates the pictures of the mirrored scene that wet streets reflect.</summary>
internal sealed class MirrorRenderer : IDisposable
{
    // Compared to the sharp picture.
    private const int BlurLevels = 2;

    private readonly GraphicsDevice device;
    private readonly PixelFormat colorFormat;
    private readonly PipelineHandle blurPipeline;
    private readonly SamplerHandle sampler;

    public MirrorRenderer(GraphicsDevice device, PixelFormat colorFormat)
    {
        this.device = device;
        this.colorFormat = colorFormat;
        blurPipeline = ShaderLibrary.CreateGraphicsPipeline(
            device, "MirrorBlur", new GraphicsPipelineDescription { ColorFormat = colorFormat });
        sampler = device.CreateSampler(
            new SamplerDescription(TextureFilter.Linear, TextureAddressMode.ClampToEdge), "Mirror");
    }

    /// <param name="graph">Receives the passes.</param>
    /// <param name="level">How often the size of the window is halved.</param>
    /// <param name="shadowMaps">Read by the shaders of the scene.</param>
    /// <param name="drawScene">Draws the mirrored scene.</param>
    public MirrorTextures AddPasses(RenderGraph graph, int level, GraphTexture[] shadowMaps, PassDrawing drawScene)
    {
        var sharp = graph.AddTexture("Reflection", colorFormat, level);
        var blurred = graph.AddTexture("Blurred reflection", colorFormat, level + BlurLevels);

        graph.AddPass(new GraphPass(RenderPass.Reflection, sharp, drawScene)
        {
            ClearColor = Vector4.Zero,
            DepthTarget = graph.AddTexture("Reflection depth", PixelFormat.Depth32Float, level),
            Reads = shadowMaps
        });
        graph.AddPass(new GraphPass(
            RenderPass.Reflection,
            blurred,
            (CommandList commands, in FrameContent content) =>
            {
                if (content.MirrorView != null)
                {
                    commands.BindPipeline(blurPipeline);
                    commands.SetConstants(new Constants(graph.GetTexture(sharp).Index, sampler.Index));
                    commands.Draw(vertexCount: 3);
                }
            })
        {
            ClearColor = Vector4.Zero,
            Reads = [sharp]
        });

        return new MirrorTextures(sharp, blurred);
    }

    public void Dispose()
    {
        device.Destroy(sampler);
        device.Destroy(blurPipeline);
    }

    /// <remarks>Must match MirrorBlur.hlsl.</remarks>
    private readonly record struct Constants(uint Source, uint Sampler);
}
