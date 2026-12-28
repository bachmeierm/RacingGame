using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal sealed unsafe class VulkanCommandList(
    Vk api,
    CommandBuffer buffer,
    BindlessDescriptors descriptors,
    GpuTimer timer,
    HandlePool<VulkanBuffer> buffers,
    HandlePool<VulkanTexture> textures,
    HandlePool<VulkanPipeline> pipelines) : CommandList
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

        if (depthTarget is { } depth)
        {
            var depthInfo = CreateDepthAttachment(depth, AttachmentStoreOp.DontCare);
            BeginRendering(texture.Extent, &attachmentInfo, &depthInfo);
        }
        else
        {
            BeginRendering(texture.Extent, &attachmentInfo, null);
        }
    }

    public override void BeginDepthRendering(TextureHandle depthTarget)
    {
        var depthInfo = CreateDepthAttachment(depthTarget, AttachmentStoreOp.Store);
        BeginRendering(textures.Get(depthTarget.Index, depthTarget.Generation).Extent, null, &depthInfo);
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
        ref readonly var target = ref pipelines.Get(pipeline.Index, pipeline.Generation);
        api.CmdBindPipeline(buffer, target.BindPoint, target.Handle);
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

    public override void Dispatch(uint groupsX, uint groupsY, uint groupsZ)
    {
        api.CmdDispatch(buffer, groupsX, groupsY, groupsZ);
    }

    protected override void SetConstants(ReadOnlySpan<byte> constants)
    {
        fixed (byte* pointer = constants)
        {
            api.CmdPushConstants(
                buffer, descriptors.PipelineLayout, BindlessDescriptors.Stages, 0, (uint)constants.Length, pointer);
        }
    }

    private RenderingAttachmentInfo CreateDepthAttachment(TextureHandle texture, AttachmentStoreOp storeOp) => new()
    {
        SType = StructureType.RenderingAttachmentInfo,
        ImageView = textures.Get(texture.Index, texture.Generation).View,
        ImageLayout = ImageLayout.DepthAttachmentOptimal,
        LoadOp = AttachmentLoadOp.Clear,
        StoreOp = storeOp
    };

    private void BeginRendering(Extent2D extent, RenderingAttachmentInfo* color, RenderingAttachmentInfo* depth)
    {
        var area = new Rect2D(extent: extent);

        var renderingInfo = new RenderingInfo
        {
            SType = StructureType.RenderingInfo,
            RenderArea = area,
            LayerCount = 1,
            ColorAttachmentCount = color == null ? 0u : 1u,
            PColorAttachments = color,
            PDepthAttachment = depth
        };

        api.CmdBeginRendering(buffer, in renderingInfo);

        // The negative height flips Vulkan's clip space, so that Y points up like in world space.
        var viewport = new Viewport(
            y: extent.Height,
            width: extent.Width,
            height: -(float)extent.Height,
            maxDepth: 1f);

        api.CmdSetViewport(buffer, 0, 1, in viewport);
        api.CmdSetScissor(buffer, 0, 1, in area);
    }
}
