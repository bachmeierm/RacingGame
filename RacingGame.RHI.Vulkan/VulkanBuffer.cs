using Buffer = Silk.NET.Vulkan.Buffer;

namespace RacingGame.RHI.Vulkan;

internal readonly record struct VulkanBuffer(Buffer Handle, MemoryAllocation Allocation);
