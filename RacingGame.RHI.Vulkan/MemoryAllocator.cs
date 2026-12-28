using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

/// <summary>
/// Creates buffers and images together with their memory. Small resources share large blocks, big ones get their own
/// memory. Blocks are kept until the allocator is disposed, so that streaming does not allocate them over and over.
/// </summary>
internal sealed unsafe class MemoryAllocator : IDisposable
{
    private const ulong BlockSize = 64 * 1024 * 1024;
    private const ulong MaxSharedSize = BlockSize / 2;
    private const int MaxFreeRangesPerBlock = 4096;

    private readonly Vk api;
    private readonly Device device;
    private readonly PhysicalDeviceMemoryProperties memoryProperties;
    private readonly List<MemoryBlock> blocks = [];

    public MemoryAllocator(Vk api, Device device, PhysicalDevice physicalDevice)
    {
        this.api = api;
        this.device = device;
        api.GetPhysicalDeviceMemoryProperties(physicalDevice, out memoryProperties);
    }

    /// <param name="size">The size in bytes.</param>
    /// <param name="usage">How the buffer is used.</param>
    /// <param name="required">Properties the memory must have. Host visible memory is mapped permanently.</param>
    /// <param name="preferred">Properties the memory should have in addition if possible.</param>
    public VulkanBuffer CreateBuffer(
        ulong size,
        BufferUsageFlags usage,
        MemoryPropertyFlags required,
        MemoryPropertyFlags preferred = MemoryPropertyFlags.None)
    {
        var createInfo = new BufferCreateInfo
        {
            SType = StructureType.BufferCreateInfo,
            Size = size,
            Usage = usage
        };

        api.CreateBuffer(device, in createInfo, null, out var buffer).ThrowIfFailed("vkCreateBuffer");
        api.GetBufferMemoryRequirements(device, buffer, out var requirements);

        var allocation = Allocate(requirements, required, preferred, isImage: false);
        api.BindBufferMemory(device, buffer, allocation.Memory, allocation.Offset).ThrowIfFailed("vkBindBufferMemory");

        return new VulkanBuffer(buffer, allocation);
    }

    public Image CreateImage(in ImageCreateInfo createInfo, out MemoryAllocation allocation)
    {
        api.CreateImage(device, in createInfo, null, out var image).ThrowIfFailed("vkCreateImage");
        api.GetImageMemoryRequirements(device, image, out var requirements);

        allocation = Allocate(requirements, MemoryPropertyFlags.DeviceLocalBit, MemoryPropertyFlags.None, isImage: true);
        api.BindImageMemory(device, image, allocation.Memory, allocation.Offset).ThrowIfFailed("vkBindImageMemory");

        return image;
    }

    public void Destroy(in VulkanBuffer buffer)
    {
        api.DestroyBuffer(device, buffer.Handle, null);
        Free(buffer.Allocation);
    }

    public void Destroy(Image image, in MemoryAllocation allocation)
    {
        api.DestroyImage(device, image, null);
        Free(allocation);
    }

    public void Dispose()
    {
        foreach (var block in blocks)
        {
            api.FreeMemory(device, block.Memory, null);
        }
    }

    private MemoryAllocation Allocate(
        in MemoryRequirements requirements,
        MemoryPropertyFlags required,
        MemoryPropertyFlags preferred,
        bool isImage)
    {
        var memoryType = FindMemoryType(requirements.MemoryTypeBits, required | preferred) ??
                         FindMemoryType(requirements.MemoryTypeBits, required) ??
                         throw new NotSupportedException($"The GPU has no memory with the properties {required}.");

        // Mapped memory is only used for few, large buffers.
        var isMapped = (required & MemoryPropertyFlags.HostVisibleBit) != 0;

        if (isMapped || requirements.Size > MaxSharedSize)
        {
            var memory = AllocateMemory(requirements.Size, memoryType);
            var pointer = isMapped ? Map(memory) : 0;

            return new MemoryAllocation(memory, Offset: 0, requirements.Size, pointer, Block: null);
        }

        foreach (var block in blocks)
        {
            // Buffers and images never share a block, so bufferImageGranularity does not matter.
            if (block.MemoryType == memoryType &&
                block.ContainsImages == isImage &&
                block.FreeList.TryAllocate(requirements.Size, requirements.Alignment, out var offset))
            {
                return new MemoryAllocation(block.Memory, offset, requirements.Size, MappedPointer: 0, block);
            }
        }

        var newBlock = new MemoryBlock(
            AllocateMemory(BlockSize, memoryType),
            new FreeList(BlockSize, MaxFreeRangesPerBlock),
            memoryType,
            isImage);

        blocks.Add(newBlock);
        newBlock.FreeList.TryAllocate(requirements.Size, requirements.Alignment, out var firstOffset);

        return new MemoryAllocation(newBlock.Memory, firstOffset, requirements.Size, MappedPointer: 0, newBlock);
    }

    private void Free(in MemoryAllocation allocation)
    {
        if (allocation.Block != null)
        {
            allocation.Block.FreeList.Free(allocation.Offset, allocation.Size);
        }
        else
        {
            api.FreeMemory(device, allocation.Memory, null);
        }
    }

    private DeviceMemory AllocateMemory(ulong size, uint memoryType)
    {
        var allocateInfo = new MemoryAllocateInfo
        {
            SType = StructureType.MemoryAllocateInfo,
            AllocationSize = size,
            MemoryTypeIndex = memoryType
        };

        api.AllocateMemory(device, in allocateInfo, null, out var memory).ThrowIfFailed("vkAllocateMemory");

        return memory;
    }

    private nint Map(DeviceMemory memory)
    {
        void* pointer = null;
        api.MapMemory(device, memory, 0, Vk.WholeSize, MemoryMapFlags.None, &pointer).ThrowIfFailed("vkMapMemory");

        return (nint)pointer;
    }

    private uint? FindMemoryType(uint allowedTypes, MemoryPropertyFlags properties)
    {
        for (var i = 0; i < memoryProperties.MemoryTypeCount; i++)
        {
            if ((allowedTypes & (1u << i)) != 0 &&
                (memoryProperties.MemoryTypes[i].PropertyFlags & properties) == properties)
            {
                return (uint)i;
            }
        }

        return null;
    }
}
