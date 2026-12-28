using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

/// <param name="Memory">The Vulkan memory. Null for images that belong to a swapchain.</param>
/// <param name="Offset">The offset in the Vulkan memory.</param>
/// <param name="Size">The size in bytes.</param>
/// <param name="MappedPointer">The address for the CPU, or 0 if the memory is not mapped.</param>
/// <param name="Block">The block that contains the allocation, or null if it has its own Vulkan memory.</param>
internal readonly record struct MemoryAllocation(
    DeviceMemory Memory,
    ulong Offset,
    ulong Size,
    nint MappedPointer,
    MemoryBlock? Block);

/// <summary>A large piece of Vulkan memory that is shared by many resources of the same kind.</summary>
internal sealed record MemoryBlock(DeviceMemory Memory, FreeList FreeList, uint MemoryType, bool ContainsImages);
