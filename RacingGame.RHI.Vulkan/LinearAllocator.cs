namespace RacingGame.RHI.Vulkan;

/// <summary>Hands out consecutive ranges of a fixed size memory area. Everything is freed at once.</summary>
internal sealed class LinearAllocator(ulong capacity)
{
    private ulong used;

    public ulong Capacity => capacity;

    public bool TryAllocate(ulong size, ulong alignment, out ulong offset)
    {
        offset = Alignment.AlignUp(used, alignment);

        if (offset > capacity || size > capacity - offset)
        {
            return false;
        }

        used = offset + size;
        return true;
    }

    public void Reset()
    {
        used = 0;
    }
}
