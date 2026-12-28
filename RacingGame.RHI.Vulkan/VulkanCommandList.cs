using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

/// <summary>Records into a command buffer whose pool is reset as a whole once the GPU has finished the frame.</summary>
internal sealed unsafe class VulkanCommandList : CommandList, IDisposable
{
    private readonly Vk api;
    private readonly Device device;
    private readonly HandlePool<VulkanTexture> textures;
    private readonly CommandPool pool;

    public VulkanCommandList(Vk api, Device device, uint queueFamily, HandlePool<VulkanTexture> textures)
    {
        this.api = api;
        this.device = device;
        this.textures = textures;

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

        api.AllocateCommandBuffers(device, in allocateInfo, out var buffer).ThrowIfFailed("vkAllocateCommandBuffers");
        Buffer = buffer;
    }

    public CommandBuffer Buffer { get; }

    public void Begin()
    {
        api.ResetCommandPool(device, pool, CommandPoolResetFlags.None).ThrowIfFailed("vkResetCommandPool");

        var beginInfo = new CommandBufferBeginInfo
        {
            SType = StructureType.CommandBufferBeginInfo,
            Flags = CommandBufferUsageFlags.OneTimeSubmitBit
        };

        api.BeginCommandBuffer(Buffer, in beginInfo).ThrowIfFailed("vkBeginCommandBuffer");
    }

    public void End()
    {
        api.EndCommandBuffer(Buffer).ThrowIfFailed("vkEndCommandBuffer");
    }

    public override void Transition(TextureHandle texture, ResourceState before, ResourceState after)
    {
        var source = before.ToImageSync();
        var destination = after.ToImageSync();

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
            Image = textures.Get(texture.Index, texture.Generation).Image,
            SubresourceRange = new ImageSubresourceRange
            {
                AspectMask = ImageAspectFlags.ColorBit,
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

        api.CmdPipelineBarrier2(Buffer, in dependency);
    }

    public override void BeginRendering(in ColorAttachment colorAttachment)
    {
        ref readonly var texture = ref textures.Get(colorAttachment.Texture.Index, colorAttachment.Texture.Generation);
        var clearColor = colorAttachment.ClearColor;

        var attachmentInfo = new RenderingAttachmentInfo
        {
            SType = StructureType.RenderingAttachmentInfo,
            ImageView = texture.View,
            ImageLayout = ImageLayout.ColorAttachmentOptimal,
            LoadOp = AttachmentLoadOp.Clear,
            StoreOp = AttachmentStoreOp.Store,
            ClearValue = new ClearValue(new ClearColorValue(clearColor.X, clearColor.Y, clearColor.Z, clearColor.W))
        };

        var renderingInfo = new RenderingInfo
        {
            SType = StructureType.RenderingInfo,
            RenderArea = new Rect2D(extent: texture.Extent),
            LayerCount = 1,
            ColorAttachmentCount = 1,
            PColorAttachments = &attachmentInfo
        };

        api.CmdBeginRendering(Buffer, in renderingInfo);
    }

    public override void EndRendering()
    {
        api.CmdEndRendering(Buffer);
    }

    public void Dispose()
    {
        api.DestroyCommandPool(device, pool, null);
    }
}
