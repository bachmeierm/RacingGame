using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws the sea at height 0 up to the horizon, and the dark land below the city.</summary>
internal sealed class SeaRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly ScenePipeline pipeline = new(
        device,
        "Sea",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    public void Draw(CommandList commands, in GpuView view)
    {
        commands.BindPipeline(pipeline.Handle);
        commands.SetConstants(new Constants(view.Buffer, view.Index));
        commands.Draw(vertexCount: 6);
    }

    public void Dispose() => pipeline.Dispose();

    /// <remarks>Must match Sea.hlsl.</remarks>
    private readonly record struct Constants(uint ViewBuffer, uint ViewIndex);
}
