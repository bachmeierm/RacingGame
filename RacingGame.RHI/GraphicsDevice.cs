using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RacingGame.RHI;

/// <summary>
/// Creates and destroys all GPU resources and paces the frames.
/// </summary>
/// <remarks>
/// Whoever creates a resource owns it and has to destroy it. Destroying invalidates the handle immediately, while the
/// resource itself lives on until the GPU has finished all frames that may use it.
/// </remarks>
public abstract class GraphicsDevice : IDisposable
{
    /// <summary>The highest number of samples that render targets can have.</summary>
    public abstract SampleCount MaxSampleCount { get; }

    public abstract Swapchain CreateSwapchain(uint width, uint height);

    /// <summary>Creates a buffer with fixed contents. Data that changes belongs in <see cref="FrameData{T}"/>.</summary>
    public BufferHandle CreateBuffer<T>(ReadOnlySpan<T> data, string name)
        where T : unmanaged
    {
        GpuLayout.ThrowIfUnpredictable<T>();

        return CreateBuffer(MemoryMarshal.AsBytes(data), name);
    }

    /// <summary>Creates a texture that shaders can sample.</summary>
    /// <param name="description">The size and format.</param>
    /// <param name="pixels">Tightly packed rows, starting at the top.</param>
    /// <param name="name">Shown in validation messages and graphics debuggers.</param>
    public abstract TextureHandle CreateTexture(
        in TextureDescription description,
        ReadOnlySpan<byte> pixels,
        string name);

    /// <summary>
    /// Creates a texture that can be drawn to and then sampled. Starts in <see cref="ResourceState.Undefined"/>.
    /// </summary>
    public abstract TextureHandle CreateRenderTarget(in TextureDescription description, string name);

    /// <summary>
    /// Creates a depth buffer for rendering. Starts in <see cref="ResourceState.Undefined"/>. With only one sample,
    /// shaders can sample it after <see cref="CommandList.BeginDepthRendering"/>.
    /// </summary>
    public abstract TextureHandle CreateDepthTarget(
        uint width,
        uint height,
        string name,
        SampleCount sampleCount = SampleCount.One);

    /// <summary>
    /// Creates a texture with three dimensions that compute shaders write and all shaders can sample. Starts in
    /// <see cref="ResourceState.Undefined"/>.
    /// </summary>
    public abstract TextureHandle CreateVolume(in VolumeDescription description, string name);

    public abstract SamplerHandle CreateSampler(in SamplerDescription description, string name);

    /// <param name="code">SPIR-V code.</param>
    /// <param name="name">Shown in validation messages and graphics debuggers.</param>
    public abstract ShaderHandle CreateShader(ReadOnlySpan<byte> code, string name);

    /// <summary>Creates a pipeline. Its shaders can be destroyed afterwards.</summary>
    public abstract PipelineHandle CreateGraphicsPipeline(in GraphicsPipelineDescription description, string name);

    /// <summary>Creates a pipeline. Its shader can be destroyed afterwards.</summary>
    /// <param name="shader">A shader with the entry point <c>ComputeMain</c>.</param>
    /// <param name="name">Shown in validation messages and graphics debuggers.</param>
    public abstract PipelineHandle CreateComputePipeline(ShaderHandle shader, string name);

    public abstract void Destroy(BufferHandle buffer);

    public abstract void Destroy(TextureHandle texture);

    public abstract void Destroy(SamplerHandle sampler);

    public abstract void Destroy(ShaderHandle shader);

    public abstract void Destroy(PipelineHandle pipeline);

    /// <summary>
    /// Starts recording the next frame. Blocks while the GPU is too many frames behind.
    /// </summary>
    /// <returns>False if the swapchain no longer matches the window and needs <see cref="Swapchain.Resize"/>.</returns>
    public abstract bool TryBeginFrame(Swapchain swapchain, out Frame frame);

    /// <summary>Reserves memory for data of the current frame.</summary>
    public FrameData<T> AllocateFrameData<T>(int count)
        where T : unmanaged
    {
        GpuLayout.ThrowIfUnpredictable<T>();

        var stride = (uint)Unsafe.SizeOf<T>();
        var bytes = AllocateFrameMemory((ulong)count * stride, stride, out var buffer, out var offset);

        return new FrameData<T>(MemoryMarshal.Cast<byte, T>(bytes), buffer, (uint)(offset / stride));
    }

    /// <summary>Submits the frame and presents its back buffer.</summary>
    public abstract void EndFrame();

    /// <summary>Gets the GPU time of a pass in the latest frame whose result is known, a few frames ago.</summary>
    /// <param name="pass">The number given to <see cref="CommandList.BeginTiming"/>.</param>
    /// <returns>The time in milliseconds, 0 if that frame did not contain the pass.</returns>
    public abstract float GetPassTime(int pass);

    public abstract void Dispose();

    protected abstract BufferHandle CreateBuffer(ReadOnlySpan<byte> data, string name);

    /// <param name="size">The size in bytes.</param>
    /// <param name="stride">The offset is a multiple of this, so that shaders can index whole elements.</param>
    /// <param name="buffer">The buffer that contains the memory.</param>
    /// <param name="offset">The offset in the buffer in bytes.</param>
    protected abstract Span<byte> AllocateFrameMemory(
        ulong size,
        uint stride,
        out BufferHandle buffer,
        out ulong offset);
}
