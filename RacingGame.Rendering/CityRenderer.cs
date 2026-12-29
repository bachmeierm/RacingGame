using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws the lights of a distant city with one instanced draw.</summary>
internal sealed class CityRenderer(GraphicsDevice device, PixelFormat colorFormat, CityLight[] lights) : IDisposable
{
    private const int VerticesPerLight = 6;

    private readonly ScenePipeline pipeline = new(
        device,
        "City",
        new GraphicsPipelineDescription { ColorFormat = colorFormat, UsesDepth = true, UsesAlphaBlending = true });

    private readonly BufferHandle lightBuffer = device.CreateBuffer<CityLight>(lights, "City lights");

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    /// <summary>Must come after the sky and the sea.</summary>
    public void Draw(CommandList commands, in GpuView view)
    {
        commands.BindPipeline(pipeline.GetHandle(view));
        commands.SetConstants(new Constants(view.Buffer, view.Index, lightBuffer.Index));
        commands.Draw(VerticesPerLight, (uint)lights.Length);
    }

    public void Dispose()
    {
        device.Destroy(lightBuffer);
        pipeline.Dispose();
    }

    /// <remarks>Must match City.hlsl.</remarks>
    private readonly record struct Constants(uint ViewBuffer, uint ViewIndex, uint LightBuffer);
}
