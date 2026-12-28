using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

/// <summary>
/// A command buffer that is recorded anew every time. It has its own pool, which is reset as a whole. The GPU must have
/// finished the previous commands before <see cref="Begin"/>.
/// </summary>
internal sealed unsafe class TransientCommandBuffer : IDisposable
{
    private readonly Vk api;
    private readonly Device device;
    private readonly CommandPool pool;

    public TransientCommandBuffer(Vk api, Device device, uint queueFamily)
    {
        this.api = api;
        this.device = device;

        var poolInfo = new CommandPoolCreateInfo
        {
            SType = StructureType.CommandPoolCreateInfo,
            Flags = CommandPoolCreateFlags.TransientBit,
            QueueFamilyIndex = queueFamily
        };

        api.CreateCommandPool(device, in poolInfo, null, out pool).ThrowIfFailed("vkCreateCommandPool");

        var allocateInfo = new CommandBufferAllocateInfo
        {
            SType = StructureType.CommandBufferAllocateInfo,
            CommandPool = pool,
            Level = CommandBufferLevel.Primary,
            CommandBufferCount = 1
        };

        api.AllocateCommandBuffers(device, in allocateInfo, out var handle).ThrowIfFailed("vkAllocateCommandBuffers");
        Handle = handle;
    }

    public CommandBuffer Handle { get; }

    public void Begin()
    {
        api.ResetCommandPool(device, pool, CommandPoolResetFlags.None).ThrowIfFailed("vkResetCommandPool");

        var beginInfo = new CommandBufferBeginInfo
        {
            SType = StructureType.CommandBufferBeginInfo,
            Flags = CommandBufferUsageFlags.OneTimeSubmitBit
        };

        api.BeginCommandBuffer(Handle, in beginInfo).ThrowIfFailed("vkBeginCommandBuffer");
    }

    public void End()
    {
        api.EndCommandBuffer(Handle).ThrowIfFailed("vkEndCommandBuffer");
    }

    public void Dispose()
    {
        api.DestroyCommandPool(device, pool, null);
    }
}
