using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal sealed unsafe class VulkanCommandList(
    Vk api,
    CommandBuffer buffer,
    BindlessDescriptors descriptors,
    GpuTimer timer,
    HandlePool<VulkanBuffer> buffers,
    HandlePool<VulkanTexture> textures,
    HandlePool<Pipeline> pipelines) : CommandList
{
    public override void Transition(TextureHandle texture, ResourceState before, ResourceState after)
    {
        ref readonly var target = ref textures.Get(texture.Index, texture.Generation);
        api.TransitionImage(buffer, target.Image, target.Aspect, before.ToImageSync(), after.ToImageSync());
    }

    public override void BeginRendering(in ColorAttachment colorAttachment, TextureHandle? depthTarget)
    {
        ref readonly var texture = ref textures.Get(colorAttachment.Texture.Index, colorAttachment.Texture.Generation);
        var clearColor = colorAttachment.ClearColor ?? default;
        var area = new Rect2D(extent: texture.Extent);

        var attachmentInfo = new RenderingAttachmentInfo
        {
            SType = StructureType.RenderingAttachmentInfo,
            ImageView = texture.View,
            ImageLayout = ImageLayout.ColorAttachmentOptimal,
            LoadOp = colorAttachment.ClearColor.HasValue ? AttachmentLoadOp.Clear : AttachmentLoadOp.Load,
            StoreOp = AttachmentStoreOp.Store,
            ClearValue = new ClearValue(new ClearColorValue(clearColor.X, clearColor.Y, clearColor.Z, clearColor.W))
        };

        if (colorAttachment.ResolveTarget is { } resolveTarget)
        {
            attachmentInfo.StoreOp = AttachmentStoreOp.DontCare;
            attachmentInfo.ResolveMode = ResolveModeFlags.AverageBit;
            attachmentInfo.ResolveImageView = textures.Get(resolveTarget.Index, resolveTarget.Generation).View;
            attachmentInfo.ResolveImageLayout = ImageLayout.ColorAttachmentOptimal;
        }

        var depthInfo = new RenderingAttachmentInfo
        {
            SType = StructureType.RenderingAttachmentInfo,
            ImageLayout = ImageLayout.DepthAttachmentOptimal,
            LoadOp = AttachmentLoadOp.Clear,
            StoreOp = AttachmentStoreOp.DontCare
        };

        if (depthTarget is { } depth)
        {
            depthInfo.ImageView = textures.Get(depth.Index, depth.Generation).View;
        }

        var renderingInfo = new RenderingInfo
        {
            SType = StructureType.RenderingInfo,
            RenderArea = area,
            LayerCount = 1,
            ColorAttachmentCount = 1,
            PColorAttachments = &attachmentInfo,
            PDepthAttachment = depthTarget.HasValue ? &depthInfo : null
        };

        api.CmdBeginRendering(buffer, in renderingInfo);

        // The negative height flips Vulkan's clip space, so that Y points up like in world space.
        var viewport = new Viewport(
            y: texture.Extent.Height,
            width: texture.Extent.Width,
            height: -(float)texture.Extent.Height,
            maxDepth: 1f);

        api.CmdSetViewport(buffer, 0, 1, in viewport);
        api.CmdSetScissor(buffer, 0, 1, in area);
    }

    public override void EndRendering()
    {
        api.CmdEndRendering(buffer);
    }

    public override void BeginTiming(int pass)
    {
        timer.BeginPass(pass);
    }

    public override void EndTiming(int pass)
    {
        timer.EndPass(pass);
    }

    public override void BindPipeline(PipelineHandle pipeline)
    {
        api.CmdBindPipeline(
            buffer, PipelineBindPoint.Graphics, pipelines.Get(pipeline.Index, pipeline.Generation));
    }

    public override void BindIndexBuffer(BufferHandle indexBuffer)
    {
        var handle = buffers.Get(indexBuffer.Index, indexBuffer.Generation).Handle;
        api.CmdBindIndexBuffer(buffer, handle, 0, IndexType.Uint16);
    }

    public override void SetScissor(int x, int y, uint width, uint height)
    {
        var scissor = new Rect2D(new Offset2D(x, y), new Extent2D(width, height));
        api.CmdSetScissor(buffer, 0, 1, in scissor);
    }

    public override void Draw(uint vertexCount, uint instanceCount = 1)
    {
        api.CmdDraw(buffer, vertexCount, instanceCount, 0, 0);
    }

    public override void DrawIndexed(uint indexCount, uint instanceCount, uint firstIndex, int vertexOffset)
    {
        api.CmdDrawIndexed(buffer, indexCount, instanceCount, firstIndex, vertexOffset, 0);
    }

    protected override void SetConstants(ReadOnlySpan<byte> constants)
    {
        fixed (byte* pointer = constants)
        {
            api.CmdPushConstants(
                buffer, descriptors.PipelineLayout, BindlessDescriptors.Stages, 0, (uint)constants.Length, pointer);
        }
    }
}
