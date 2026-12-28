using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws an endless ground plane at height 0 with a grid.</summary>
internal sealed class GroundRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private readonly PipelineHandle pipeline = ShaderLibrary.CreateGraphicsPipeline(
        device,
        "Ground",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true });

    public void Draw(CommandList commands, in FrameData<ViewConstants> view)
    {
        commands.BindPipeline(pipeline);
        commands.SetConstants(new Constants(view.Buffer.Index, view.FirstElement));
        commands.Draw(vertexCount: 6);
    }

    public void Dispose()
    {
        device.Destroy(pipeline);
    }

    /// <remarks>Must match Ground.hlsl.</remarks>
    private readonly record struct Constants(uint ViewBuffer, uint ViewIndex);
}
