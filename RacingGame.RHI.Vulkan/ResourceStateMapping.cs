using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal readonly record struct ImageSync(PipelineStageFlags2 Stages, AccessFlags2 Access, ImageLayout Layout);

internal static class ResourceStateMapping
{
    public static ImageSync ToImageSync(this ResourceState state) => state switch
    {
        // Waits for all earlier work. That includes the semaphore wait for an acquired swapchain image and the
        // previous frame, which may have written to the same render target.
        ResourceState.Undefined => new ImageSync(
            PipelineStageFlags2.AllCommandsBit,
            AccessFlags2.MemoryWriteBit,
            ImageLayout.Undefined),

        ResourceState.ColorTarget => new ImageSync(
            PipelineStageFlags2.ColorAttachmentOutputBit,
            AccessFlags2.ColorAttachmentReadBit | AccessFlags2.ColorAttachmentWriteBit,
            ImageLayout.ColorAttachmentOptimal),

        ResourceState.DepthTarget => new ImageSync(
            PipelineStageFlags2.EarlyFragmentTestsBit | PipelineStageFlags2.LateFragmentTestsBit,
            AccessFlags2.DepthStencilAttachmentReadBit | AccessFlags2.DepthStencilAttachmentWriteBit,
            ImageLayout.DepthAttachmentOptimal),

        ResourceState.ShaderRead => new ImageSync(
            PipelineStageFlags2.VertexShaderBit | PipelineStageFlags2.FragmentShaderBit |
            PipelineStageFlags2.ComputeShaderBit,
            AccessFlags2.ShaderSampledReadBit,
            ImageLayout.ShaderReadOnlyOptimal),

        ResourceState.ShaderWrite => new ImageSync(
            PipelineStageFlags2.ComputeShaderBit,
            AccessFlags2.ShaderStorageReadBit | AccessFlags2.ShaderStorageWriteBit,
            ImageLayout.General),

        // The semaphore that is signaled for the present makes the image available, no access is needed here.
        ResourceState.Present => new ImageSync(
            PipelineStageFlags2.None,
            AccessFlags2.None,
            ImageLayout.PresentSrcKhr),

        _ => throw new ArgumentOutOfRangeException(nameof(state), state, message: null)
    };
}
