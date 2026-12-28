using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace RacingGame.RHI.Vulkan;

/// <summary>
/// Copies data to GPU memory. The copies are collected and submitted in front of the next frame, or immediately if the
/// staging memory is full.
/// </summary>
internal sealed unsafe class Uploader : IDisposable
{
    private const ulong StagingCapacity = 64 * 1024 * 1024;

    // Covers the texel sizes of all formats and the preferred copy offset of common GPUs.
    private const ulong StagingAlignment = 16;

    private readonly Vk api;
    private readonly Queue queue;
    private readonly TransientCommandBuffer commands;
    private readonly MappedBuffer staging;

    public Uploader(Vk api, Device device, Queue queue, uint queueFamily, MemoryAllocator memory)
    {
        this.api = api;
        this.queue = queue;
        commands = new TransientCommandBuffer(api, device, queueFamily);
        staging = new MappedBuffer(memory, StagingCapacity, BufferUsageFlags.TransferSrcBit);
    }

    public CommandBuffer CommandBuffer => commands.Handle;

    /// <summary>True between <see cref="Begin"/> and <see cref="End"/>.</summary>
    public bool IsRecording { get; private set; }

    public void Begin()
    {
        staging.Reset();
        commands.Begin();
        IsRecording = true;
    }

    public void End()
    {
        commands.End();
        IsRecording = false;
    }

    public void Upload(ReadOnlySpan<byte> data, Buffer destination)
    {
        var region = new BufferCopy
        {
            SrcOffset = Stage(data),
            Size = (ulong)data.Length
        };

        api.CmdCopyBuffer(CommandBuffer, staging.Buffer.Handle, destination, 1, in region);

        var barrier = new BufferMemoryBarrier2
        {
            SType = StructureType.BufferMemoryBarrier2,
            SrcStageMask = PipelineStageFlags2.CopyBit,
            SrcAccessMask = AccessFlags2.TransferWriteBit,
            DstStageMask = PipelineStageFlags2.AllCommandsBit,
            DstAccessMask = AccessFlags2.ShaderReadBit | AccessFlags2.IndexReadBit,
            SrcQueueFamilyIndex = Vk.QueueFamilyIgnored,
            DstQueueFamilyIndex = Vk.QueueFamilyIgnored,
            Buffer = destination,
            Size = Vk.WholeSize
        };

        var dependency = new DependencyInfo
        {
            SType = StructureType.DependencyInfo,
            BufferMemoryBarrierCount = 1,
            PBufferMemoryBarriers = &barrier
        };

        api.CmdPipelineBarrier2(CommandBuffer, in dependency);
    }

    /// <summary>Fills a new image and prepares it for sampling.</summary>
    public void Upload(ReadOnlySpan<byte> pixels, Image destination, Extent2D extent)
    {
        var stagingOffset = Stage(pixels);

        api.TransitionImage(
            CommandBuffer,
            destination,
            ImageAspectFlags.ColorBit,
            new ImageSync(PipelineStageFlags2.None, AccessFlags2.None, ImageLayout.Undefined),
            new ImageSync(
                PipelineStageFlags2.CopyBit,
                AccessFlags2.TransferWriteBit,
                ImageLayout.TransferDstOptimal));

        var region = new BufferImageCopy
        {
            BufferOffset = stagingOffset,
            ImageSubresource = new ImageSubresourceLayers
            {
                AspectMask = ImageAspectFlags.ColorBit,
                LayerCount = 1
            },
            ImageExtent = new Extent3D(extent.Width, extent.Height, 1)
        };

        api.CmdCopyBufferToImage(
            CommandBuffer, staging.Buffer.Handle, destination, ImageLayout.TransferDstOptimal, 1, in region);

        api.TransitionImage(
            CommandBuffer,
            destination,
            ImageAspectFlags.ColorBit,
            new ImageSync(
                PipelineStageFlags2.CopyBit,
                AccessFlags2.TransferWriteBit,
                ImageLayout.TransferDstOptimal),
            new ImageSync(
                PipelineStageFlags2.AllCommandsBit,
                AccessFlags2.ShaderReadBit,
                ImageLayout.ShaderReadOnlyOptimal));
    }

    public void Dispose()
    {
        commands.Dispose();
        staging.Dispose();
    }

    private ulong Stage(ReadOnlySpan<byte> data)
    {
        var size = (ulong)data.Length;

        if (size > staging.Capacity)
        {
            throw new ArgumentException($"{size} bytes exceed the limit of {staging.Capacity} bytes for one resource.");
        }

        if (!staging.TryAllocate(size, StagingAlignment, out var bytes, out var offset))
        {
            Flush();
            staging.TryAllocate(size, StagingAlignment, out bytes, out offset);
        }

        data.CopyTo(bytes);

        return offset;
    }

    /// <summary>Submits the copies collected so far and waits for them, so that the staging memory is free again.</summary>
    private void Flush()
    {
        End();

        var commandInfo = new CommandBufferSubmitInfo
        {
            SType = StructureType.CommandBufferSubmitInfo,
            CommandBuffer = CommandBuffer
        };

        var submitInfo = new SubmitInfo2
        {
            SType = StructureType.SubmitInfo2,
            CommandBufferInfoCount = 1,
            PCommandBufferInfos = &commandInfo
        };

        api.QueueSubmit2(queue, 1, in submitInfo, default).ThrowIfFailed("vkQueueSubmit2");
        api.QueueWaitIdle(queue).ThrowIfFailed("vkQueueWaitIdle");

        Begin();
    }
}
