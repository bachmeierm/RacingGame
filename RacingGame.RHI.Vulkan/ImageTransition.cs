using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal static class ImageTransition
{
    public static unsafe void TransitionImage(
        this Vk api,
        CommandBuffer commandBuffer,
        Image image,
        ImageAspectFlags aspect,
        ImageSync source,
        ImageSync destination)
    {
        var barrier = new ImageMemoryBarrier2
        {
            SType = StructureType.ImageMemoryBarrier2,
            SrcStageMask = source.Stages,
            SrcAccessMask = source.Access,
            DstStageMask = destination.Stages,
            DstAccessMask = destination.Access,
            OldLayout = source.Layout,
            NewLayout = destination.Layout,
            SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
            DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
            Image = image,
            SubresourceRange = new ImageSubresourceRange
            {
                AspectMask = aspect,
                LevelCount = Vk.RemainingMipLevels,
                LayerCount = Vk.RemainingArrayLayers
            }
        };

        var dependency = new DependencyInfo
        {
            SType = StructureType.DependencyInfo,
            ImageMemoryBarrierCount = 1,
            PImageMemoryBarriers = &barrier
        };

        api.CmdPipelineBarrier2(commandBuffer, in dependency);
    }
}
