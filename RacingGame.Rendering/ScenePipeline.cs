using RacingGame.RHI;

namespace RacingGame.Rendering;

/// <summary>A pipeline that draws parts of the scene. Follows the number of samples of its targets.</summary>
/// <param name="device">Creates the pipeline.</param>
/// <param name="shaderName">The name of the .hlsl file without its extension.</param>
/// <param name="description">The remaining settings. Its shaders and samples are replaced.</param>
internal sealed class ScenePipeline(
    GraphicsDevice device,
    string shaderName,
    GraphicsPipelineDescription description) : IDisposable
{
    /// <summary>Only valid after <see cref="Create"/>, and until it is called again.</summary>
    public PipelineHandle Handle { get; private set; }

    /// <summary>Draws the mirrored scene, which only has one sample per pixel. Always valid.</summary>
    public PipelineHandle MirrorHandle { get; } = ShaderLibrary.CreateGraphicsPipeline(
        device, shaderName, description with { SampleCount = SampleCount.One });

    /// <summary>The pipeline for a view.</summary>
    public PipelineHandle GetHandle(in GpuView view) => view.IsMirror ? MirrorHandle : Handle;

    /// <summary>Creates the pipeline or replaces it. Takes too long for a frame of the game.</summary>
    public void Create(SampleCount sampleCount)
    {
        DestroyHandle();
        Handle = ShaderLibrary.CreateGraphicsPipeline(
            device, shaderName, description with { SampleCount = sampleCount });
    }

    public void Dispose()
    {
        DestroyHandle();
        device.Destroy(MirrorHandle);
    }

    private void DestroyHandle()
    {
        if (Handle != default)
        {
            device.Destroy(Handle);
            Handle = default;
        }
    }
}
