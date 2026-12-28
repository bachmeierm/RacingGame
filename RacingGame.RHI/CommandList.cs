using System.Runtime.InteropServices;

namespace RacingGame.RHI;

public abstract class CommandList
{
    /// <summary>The size every GPU supports for <see cref="SetConstants{T}"/>.</summary>
    public const int MaxConstantsSize = 128;

    /// <summary>The number of passes per frame that <see cref="BeginTiming"/> can measure.</summary>
    public const int MaxTimedPasses = 16;

    public abstract void Transition(TextureHandle texture, ResourceState before, ResourceState after);

    /// <summary>
    /// Starts drawing to the full size of the attachment. Y points up in clip space. Depth is reversed: it is cleared
    /// to 0, which is infinitely far away, and closer fragments have greater values.
    /// </summary>
    /// <param name="colorAttachment">The render target.</param>
    /// <param name="depthTarget">
    /// A texture of the same size in <see cref="ResourceState.DepthTarget"/>. Its contents are lost afterwards.
    /// </param>
    public abstract void BeginRendering(in ColorAttachment colorAttachment, TextureHandle? depthTarget = null);

    /// <summary>
    /// Starts drawing only depth to the full size of a texture, whose contents are kept. Otherwise like
    /// <see cref="BeginRendering"/>.
    /// </summary>
    /// <param name="depthTarget">A texture in <see cref="ResourceState.DepthTarget"/>.</param>
    public abstract void BeginDepthRendering(TextureHandle depthTarget);

    public abstract void EndRendering();

    /// <summary>
    /// Starts to measure the GPU time of a pass. <see cref="GraphicsDevice.GetPassTime"/> returns the result.
    /// </summary>
    /// <param name="pass">From 0 to <see cref="MaxTimedPasses"/> - 1, once per frame.</param>
    public abstract void BeginTiming(int pass);

    public abstract void EndTiming(int pass);

    public abstract void BindPipeline(PipelineHandle pipeline);

    /// <summary>Binds a buffer of 16 bit indices.</summary>
    public abstract void BindIndexBuffer(BufferHandle buffer);

    /// <summary>
    /// Limits drawing to a rectangle in pixels from the top left corner, until <see cref="EndRendering"/>.
    /// </summary>
    public abstract void SetScissor(int x, int y, uint width, uint height);

    /// <summary>Sets the push constants for the following draws and dispatches.</summary>
    public void SetConstants<T>(in T constants)
        where T : unmanaged
    {
        GpuLayout.ThrowIfUnpredictable<T>();
        SetConstants(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in constants)));
    }

    /// <param name="vertexCount">The number of vertices per instance.</param>
    /// <param name="instanceCount">The number of instances.</param>
    public abstract void Draw(uint vertexCount, uint instanceCount = 1);

    /// <param name="indexCount">The number of indices per instance.</param>
    /// <param name="instanceCount">The number of instances.</param>
    /// <param name="firstIndex">The position of the first index in the index buffer.</param>
    /// <param name="vertexOffset">Added to every index before the shader receives it as the vertex id.</param>
    public abstract void DrawIndexed(
        uint indexCount,
        uint instanceCount = 1,
        uint firstIndex = 0,
        int vertexOffset = 0);

    /// <summary>
    /// Runs the bound compute pipeline. Only valid outside of rendering. The numbers of groups are multiplied by the
    /// size of a group in the shader.
    /// </summary>
    public abstract void Dispatch(uint groupsX, uint groupsY, uint groupsZ);

    protected abstract void SetConstants(ReadOnlySpan<byte> constants);
}
