using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal readonly record struct VulkanTexture(
    Image Image,
    ImageView View,
    Extent2D Extent,
    MemoryAllocation Allocation);
