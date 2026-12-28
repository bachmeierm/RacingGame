using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

/// <summary>A buffer the CPU writes directly. Its memory is handed out linearly and reused after a reset.</summary>
internal sealed unsafe class MappedBuffer : IDisposable
{
    private readonly MemoryAllocator memory;
    private readonly LinearAllocator allocator;

    public MappedBuffer(
        MemoryAllocator memory,
        ulong capacity,
        BufferUsageFlags usage,
        MemoryPropertyFlags preferred = MemoryPropertyFlags.None)
    {
        this.memory = memory;
        allocator = new LinearAllocator(capacity);

        Buffer = memory.CreateBuffer(
            capacity,
            usage,
            MemoryPropertyFlags.HostVisibleBit | MemoryPropertyFlags.HostCoherentBit,
            preferred);
    }

    public VulkanBuffer Buffer { get; }

    public ulong Capacity => allocator.Capacity;

    public bool TryAllocate(ulong size, ulong alignment, out Span<byte> bytes, out ulong offset)
    {
        if (!allocator.TryAllocate(size, alignment, out offset))
        {
            bytes = default;
            return false;
        }

        bytes = new Span<byte>((byte*)Buffer.Allocation.MappedPointer + offset, (int)size);
        return true;
    }

    public void Reset()
    {
        allocator.Reset();
    }

    public void Dispose()
    {
        memory.Destroy(Buffer);
    }
}
