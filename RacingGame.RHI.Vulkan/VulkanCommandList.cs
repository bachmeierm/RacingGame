using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal sealed unsafe class VulkanCommandList(
    Vk api,
    CommandBuffer buffer,
    BindlessDescriptors descriptors,
    HandlePool<VulkanTexture> textures,
    HandlePool<Pipeline> pipelines) : CommandList
{
    public override void Transition(TextureHandle texture, ResourceState before, ResourceState after)
    {
        var image = textures.Get(texture.Index, texture.Generation).Image;
        api.TransitionImage(buffer, image, before.ToImageSync(), after.ToImageSync());
    }

    public override void BeginRendering(in ColorAttachment colorAttachment)
    {
        ref readonly var texture = ref textures.Get(colorAttachment.Texture.Index, colorAttachment.Texture.Generation);
        var clearColor = colorAttachment.ClearColor;
        var area = new Rect2D(extent: texture.Extent);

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
            RenderArea = area,
            LayerCount = 1,
            ColorAttachmentCount = 1,
            PColorAttachments = &attachmentInfo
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

    public override void BindPipeline(PipelineHandle pipeline)
    {
        api.CmdBindPipeline(
            buffer, PipelineBindPoint.Graphics, pipelines.Get(pipeline.Index, pipeline.Generation));
    }

    public override void Draw(uint vertexCount)
    {
        api.CmdDraw(buffer, vertexCount, 1, 0, 0);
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
