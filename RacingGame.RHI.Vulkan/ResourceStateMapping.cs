using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal readonly record struct ImageSync(PipelineStageFlags2 Stages, AccessFlags2 Access, ImageLayout Layout);

internal static class ResourceStateMapping
{
    public static ImageSync ToImageSync(this ResourceState state) => state switch
    {
        // Waits for all earlier work, which includes the semaphore wait for an acquired swapchain image.
        ResourceState.Undefined => new ImageSync(
            PipelineStageFlags2.AllCommandsBit,
            AccessFlags2.None,
            ImageLayout.Undefined),

        ResourceState.ColorTarget => new ImageSync(
            PipelineStageFlags2.ColorAttachmentOutputBit,
            AccessFlags2.ColorAttachmentReadBit | AccessFlags2.ColorAttachmentWriteBit,
            ImageLayout.ColorAttachmentOptimal),

        // The semaphore that is signaled for the present makes the image available, no access is needed here.
        ResourceState.Present => new ImageSync(
            PipelineStageFlags2.None,
            AccessFlags2.None,
            ImageLayout.PresentSrcKhr),

        _ => throw new ArgumentOutOfRangeException(nameof(state), state, message: null)
    };
}
