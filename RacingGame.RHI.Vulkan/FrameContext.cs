using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace RacingGame.RHI.Vulkan;

/// <summary>Everything a frame in flight needs for itself. Reused once the GPU has finished the frame.</summary>
/// <param name="Commands">The command buffer behind <paramref name="CommandList"/>.</param>
/// <param name="CommandList">Records the frame.</param>
/// <param name="Timer">Measures the passes of the frame.</param>
/// <param name="ImageAvailable">Signaled when the back buffer can be drawn to.</param>
/// <param name="Uploader">Collects the uploads that run in front of the frame.</param>
/// <param name="FrameData">The memory for <see cref="FrameData{T}"/>.</param>
/// <param name="FrameDataHandle">Makes <paramref name="FrameData"/> visible to shaders.</param>
internal sealed record FrameContext(
    TransientCommandBuffer Commands,
    VulkanCommandList CommandList,
    GpuTimer Timer,
    Semaphore ImageAvailable,
    Uploader Uploader,
    MappedBuffer FrameData,
    BufferHandle FrameDataHandle);
