using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws the sky wherever nothing else is visible.</summary>
internal sealed class SkyRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly ScenePipeline pipeline = new(
        device,
        "Sky",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    /// <summary>Must come after everything that hides the sky.</summary>
    public void Draw(CommandList commands, in GpuView view)
    {
        commands.BindPipeline(pipeline.GetHandle(view));
        commands.SetConstants(new Constants(view.Buffer, view.Index));
        commands.Draw(vertexCount: 3);
    }

    public void Dispose() => pipeline.Dispose();

    /// <remarks>Must match Sky.hlsl.</remarks>
    private readonly record struct Constants(uint ViewBuffer, uint ViewIndex);
}
