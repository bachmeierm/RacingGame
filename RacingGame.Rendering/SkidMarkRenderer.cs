using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>Draws the marks of tires on top of the ground with one instanced draw.</summary>
internal sealed class SkidMarkRenderer(GraphicsDevice device, PixelFormat colorFormat) : IDisposable
{
    private const int VerticesPerMark = 6;

    private readonly ScenePipeline pipeline = new(
        device,
        "SkidMark",
        new GraphicsPipelineDescription
        {
            ColorFormat = colorFormat,
            UsesDepth = true,
            UsesAlphaBlending = true,
            IsDoubleSided = true
        });

    /// <summary>Must be called before drawing and whenever the number of samples changes.</summary>
    public void CreatePipeline(SampleCount sampleCount) => pipeline.Create(sampleCount);

    public void Draw(
        CommandList commands,
        in GpuView view,
        ReadOnlySpan<SkidMarkInstance> marks)
    {
        if (marks.IsEmpty)
        {
            return;
        }

        var instances = device.AllocateFrameData<SkidMarkInstance>(marks.Length);
        marks.CopyTo(instances.Elements);

        commands.BindPipeline(pipeline.Handle);
        commands.SetConstants(new Constants(
            view.Buffer, view.Index, instances.Buffer.Index, instances.FirstElement));
        commands.Draw(VerticesPerMark, (uint)marks.Length);
    }

    public void Dispose()
    {
        pipeline.Dispose();
    }

    /// <remarks>Must match SkidMark.hlsl.</remarks>
    private readonly record struct Constants(
        uint ViewBuffer,
        uint ViewIndex,
        uint MarkBuffer,
        uint FirstMark);
}
