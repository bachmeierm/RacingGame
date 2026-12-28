using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws an endless ground plane at height 0 with a grid.</summary>
internal sealed class GroundRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly ScenePipeline pipeline = new(
        device,
        "Ground",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    public void Draw(CommandList commands, in FrameData<ViewConstants> view)
    {
        commands.BindPipeline(pipeline.Handle);
        commands.SetConstants(new Constants(view.Buffer.Index, view.FirstElement));
        commands.Draw(vertexCount: 6);
    }

    public void Dispose()
    {
        pipeline.Dispose();
    }

    /// <remarks>Must match Ground.hlsl.</remarks>
    private readonly record struct Constants(uint ViewBuffer, uint ViewIndex);
}
