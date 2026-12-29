using Silk.NET.Core.Contexts;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace RacingGame.RHI.Vulkan;

public sealed unsafe class VulkanDevice : GraphicsDevice
{
    private const int FramesInFlight = 2;
    private const ulong FrameDataCapacity = 16 * 1024 * 1024;

    // Every buffer can hold vertices and indices, which costs nothing and keeps the API simple.
    private const BufferUsageFlags ShaderBufferUsage =
        BufferUsageFlags.StorageBufferBit | BufferUsageFlags.IndexBufferBit;

    private const int BufferCapacity = 4096;
    private const int TextureCapacity = 4096;
    private const int SamplerCapacity = 64;
    private const int ShaderCapacity = 256;
    private const int PipelineCapacity = 256;

    private readonly VulkanInstance instance;
    private readonly uint queueFamily;
    private readonly MemoryAllocator memory;
    private readonly BindlessDescriptors descriptors;

    private readonly HandlePool<VulkanBuffer> buffers = new(BufferCapacity);
    private readonly HandlePool<Sampler> samplers = new(SamplerCapacity);
    private readonly HandlePool<ShaderModule> shaders = new(ShaderCapacity);
    private readonly HandlePool<VulkanPipeline> pipelines = new(PipelineCapacity);

    // Every slot can only be waiting once, so the queue never overflows.
    private readonly DeletionQueue<RetiredResource> retiredResources =
        new(BufferCapacity + TextureCapacity + SamplerCapacity + ShaderCapacity + PipelineCapacity);

    // Fills all unused texture slots. It is the first texture, so an index that was never set refers to it as well.
    private readonly TextureHandle errorTexture;

    private readonly FrameContext[] frames = new FrameContext[FramesInFlight];
    private readonly float[] passTimes = new float[CommandList.MaxTimedPasses];

    // Counts finished frames: the GPU signals the number of each frame when it is done.
    private readonly Semaphore frameTimeline;

    // Starts at 1, because the timeline starts at 0.
    private ulong frameNumber = 1;
    private VulkanSwapchain? frameSwapchain;

    /// <param name="surface">The window to present to.</param>
    /// <param name="onValidationMessage">
    /// Receives warnings and errors of the Vulkan validation layer, possibly from other threads. Must not throw.
    /// Validation is off if this is null.
    /// </param>
    /// <param name="validateShaders">
    /// Lets the validation also find invalid bindless indices in shaders, which multiplies the time on the GPU.
    /// </param>
    public VulkanDevice(IVkSurface surface, Action<string>? onValidationMessage = null, bool validateShaders = false)
    {
        instance = new VulkanInstance(surface, onValidationMessage, validateShaders);

        if (!Api.TryGetInstanceExtension(Instance, out KhrSurface surfaceExtension))
        {
            throw new NotSupportedException($"{KhrSurface.ExtensionName} is not available.");
        }

        SurfaceExtension = surfaceExtension;
        Surface = new SurfaceKHR(surface.Create<AllocationCallbacks>(Instance.ToHandle(), null).Handle);

        (PhysicalDevice, queueFamily) = PhysicalDeviceSelection.Select(Api, Instance, SurfaceExtension, Surface);
        Api.GetPhysicalDeviceProperties(PhysicalDevice, out var properties);
        MaxSampleCount = SampleCountMapping.GetMaximum(properties.Limits);
        Handle = RequiredFeatures.CreateDevice(Api, PhysicalDevice, queueFamily);
        Api.GetDeviceQueue(Handle, queueFamily, 0, out var queue);
        Queue = queue;

        memory = new MemoryAllocator(Api, Handle, PhysicalDevice);
        descriptors = new BindlessDescriptors(Api, Handle, TextureCapacity, SamplerCapacity, BufferCapacity);
        frameTimeline = CreateSemaphore(SemaphoreType.Timeline, "Frame timeline");

        for (var i = 0; i < FramesInFlight; i++)
        {
            frames[i] = CreateFrameContext(i);
        }

        errorTexture = CreateTexture(
            new TextureDescription(Width: 1, Height: 1, PixelFormat.Rgba8Srgb), [255, 0, 255, 255], "Error");

        for (uint i = 0; i < TextureCapacity; i++)
        {
            SetErrorTexture(i);
        }
    }

    public override SampleCount MaxSampleCount { get; }

    internal Vk Api => instance.Api;

    internal Instance Instance => instance.Handle;

    internal KhrSurface SurfaceExtension { get; }

    internal SurfaceKHR Surface { get; }

    internal PhysicalDevice PhysicalDevice { get; }

    internal Device Handle { get; }

    internal Queue Queue { get; }

    internal HandlePool<VulkanTexture> Textures { get; } = new(TextureCapacity);

    internal bool IsRecording => frameSwapchain != null;

    private FrameContext CurrentFrame => frames[frameNumber % FramesInFlight];

    public override Swapchain CreateSwapchain(uint width, uint height) => new VulkanSwapchain(this, width, height);

    public override TextureHandle CreateTexture(
        in TextureDescription description,
        ReadOnlySpan<byte> pixels,
        string name)
    {
        var expectedSize = (ulong)description.Width * description.Height * description.Format.GetBytesPerPixel();

        if ((ulong)pixels.Length != expectedSize)
        {
            throw new ArgumentException($"'{name}' needs {expectedSize} bytes, but got {pixels.Length}.");
        }


        var handle = CreateImage(
            description,
            ImageUsageFlags.SampledBit | ImageUsageFlags.TransferDstBit,
            ImageAspectFlags.ColorBit,
            name);

        ref readonly var texture = ref Textures.Get(handle.Index, handle.Generation);
        BeginUploads().Upload(pixels, texture.Image, texture.Extent);
        descriptors.SetTexture(handle.Index, texture.View);

        return handle;
    }

    public override TextureHandle CreateRenderTarget(in TextureDescription description, string name) =>
        CreateTarget(description, ImageUsageFlags.ColorAttachmentBit, ImageAspectFlags.ColorBit, name);

    public override TextureHandle CreateDepthTarget(
        uint width,
        uint height,
        string name,
        SampleCount sampleCount) => CreateTarget(
        new TextureDescription(width, height, PixelFormat.Depth32Float) { SampleCount = sampleCount },
        ImageUsageFlags.DepthStencilAttachmentBit,
        ImageAspectFlags.DepthBit,
        name);

    public override TextureHandle CreateVolume(in VolumeDescription description, string name)
    {
        var handle = CreateImage(
            new ImageCreateInfo
            {
                ImageType = ImageType.Type3D,
                Format = description.Format.ToVulkan(),
                Extent = new Extent3D(description.Width, description.Height, description.Depth),
                Samples = SampleCountFlags.Count1Bit,
                Usage = ImageUsageFlags.StorageBit | ImageUsageFlags.SampledBit
            },
            ImageViewType.Type3D,
            ImageAspectFlags.ColorBit,
            name);

        var view = Textures.Get(handle.Index, handle.Generation).View;
        descriptors.SetTexture(handle.Index, view);
        descriptors.SetVolume(handle.Index, view);

        return handle;
    }

    public override SamplerHandle CreateSampler(in SamplerDescription description, string name)
    {
        var filter = description.Filter == TextureFilter.Linear ? Filter.Linear : Filter.Nearest;

        var addressMode = description.AddressMode == TextureAddressMode.Repeat
            ? SamplerAddressMode.Repeat
            : SamplerAddressMode.ClampToEdge;

        var createInfo = new SamplerCreateInfo
        {
            SType = StructureType.SamplerCreateInfo,
            MagFilter = filter,
            MinFilter = filter,
            AddressModeU = addressMode,
            AddressModeV = addressMode,
            AddressModeW = addressMode,
            CompareEnable = description.ComparesDepth,
            CompareOp = CompareOp.GreaterOrEqual
        };

        Api.CreateSampler(Handle, in createInfo, null, out var sampler).ThrowIfFailed("vkCreateSampler");
        SetName(ObjectType.Sampler, sampler.Handle, name);

        var (index, generation) = samplers.Add(sampler);
        descriptors.SetSampler(index, sampler);

        return new SamplerHandle(index, generation);
    }

    public override ShaderHandle CreateShader(ReadOnlySpan<byte> code, string name)
    {
        fixed (byte* pointer = code)
        {
            var createInfo = new ShaderModuleCreateInfo
            {
                SType = StructureType.ShaderModuleCreateInfo,
                CodeSize = (nuint)code.Length,
                PCode = (uint*)pointer
            };

            Api.CreateShaderModule(Handle, in createInfo, null, out var shader).ThrowIfFailed("vkCreateShaderModule");
            SetName(ObjectType.ShaderModule, shader.Handle, name);

            var (index, generation) = shaders.Add(shader);
            return new ShaderHandle(index, generation);
        }
    }

    public override PipelineHandle CreateGraphicsPipeline(in GraphicsPipelineDescription description, string name)
    {
        return AddPipeline(PipelineBindPoint.Graphics, name, PipelineFactory.CreateGraphicsPipeline(
            Api,
            Handle,
            descriptors.PipelineLayout,
            shaders.Get(description.VertexShader.Index, description.VertexShader.Generation),
            description.ColorFormat.HasValue
                ? shaders.Get(description.FragmentShader.Index, description.FragmentShader.Generation)
                : null,
            description));
    }

    public override PipelineHandle CreateComputePipeline(ShaderHandle shader, string name) => AddPipeline(
        PipelineBindPoint.Compute,
        name,
        PipelineFactory.CreateComputePipeline(
            Api, Handle, descriptors.PipelineLayout, shaders.Get(shader.Index, shader.Generation)));

    public override void Destroy(BufferHandle buffer)
    {
        if (buffers.Get(buffer.Index, buffer.Generation).Allocation.MappedPointer != 0)
        {
            throw new InvalidOperationException("The buffer for frame data belongs to the device.");
        }

        buffers.Retire(buffer.Index, buffer.Generation);
        DestroyAfterCurrentFrame(ResourceKind.Buffer, buffer.Index);
    }

    public override void Destroy(TextureHandle texture)
    {
        if (Textures.Get(texture.Index, texture.Generation).Allocation.Memory.Handle == 0)
        {
            throw new InvalidOperationException("Back buffers belong to their swapchain.");
        }

        Textures.Retire(texture.Index, texture.Generation);
        DestroyAfterCurrentFrame(ResourceKind.Texture, texture.Index);
    }

    public override void Destroy(SamplerHandle sampler)
    {
        samplers.Retire(sampler.Index, sampler.Generation);
        DestroyAfterCurrentFrame(ResourceKind.Sampler, sampler.Index);
    }

    public override void Destroy(ShaderHandle shader)
    {
        shaders.Retire(shader.Index, shader.Generation);
        DestroyAfterCurrentFrame(ResourceKind.Shader, shader.Index);
    }

    public override void Destroy(PipelineHandle pipeline)
    {
        pipelines.Retire(pipeline.Index, pipeline.Generation);
        DestroyAfterCurrentFrame(ResourceKind.Pipeline, pipeline.Index);
    }

    public override bool TryBeginFrame(Swapchain swapchain, out Frame frame)
    {
        if (IsRecording)
        {
            throw new InvalidOperationException("The previous frame has not ended.");
        }

        var vulkanSwapchain = (VulkanSwapchain)swapchain;
        var context = CurrentFrame;
        var finishedFrame = WaitForFrameContext();

        if (!vulkanSwapchain.TryAcquire(context.ImageAvailable))
        {
            frame = default;
            return false;
        }

        DestroyRetiredResources(finishedFrame);

        frameSwapchain = vulkanSwapchain;
        context.FrameData.Reset();
        context.Commands.Begin();
        context.Timer.BeginFrame(passTimes);
        descriptors.Bind(context.Commands.Handle);
        frame = new Frame(context.CommandList, vulkanSwapchain.CurrentBackBuffer);

        return true;
    }

    public override void EndFrame()
    {
        if (frameSwapchain == null)
        {
            throw new InvalidOperationException("No frame has begun.");
        }

        CurrentFrame.Commands.End();
        Submit(CurrentFrame, frameSwapchain.CurrentRenderFinished);
        frameSwapchain.Present();

        frameSwapchain = null;
        frameNumber++;
    }

    public override float GetPassTime(int pass) => passTimes[pass];

    public override void Dispose()
    {
        WaitIdle();

        // The error texture replaces the others when they are destroyed, so it has to go last.
        DestroyRetiredResources(finishedFrame: ulong.MaxValue);
        DestroyTexture(errorTexture.Index);

        foreach (var frame in frames)
        {
            frame.Commands.Dispose();
            frame.Timer.Dispose();
            Api.DestroySemaphore(Handle, frame.ImageAvailable, null);
            frame.Uploader.Dispose();
            frame.FrameData.Dispose();
        }

        Api.DestroySemaphore(Handle, frameTimeline, null);
        descriptors.Dispose();
        memory.Dispose();
        Api.DestroyDevice(Handle, null);
        SurfaceExtension.DestroySurface(Instance, Surface, null);
        SurfaceExtension.Dispose();
        instance.Dispose();
    }

    /// <summary>
    /// Blocks until the GPU is idle. Ignores failure: it means the device is lost, so nothing is running anymore, and
    /// throwing while disposing would hide the original error.
    /// </summary>
    internal void WaitIdle()
    {
        _ = Api.DeviceWaitIdle(Handle);
    }

    internal Semaphore CreateBinarySemaphore(string name) => CreateSemaphore(SemaphoreType.Binary, name);

    internal ImageView CreateImageView(
        Image image,
        Format format,
        ImageAspectFlags aspect,
        ImageViewType type = ImageViewType.Type2D)
    {
        var createInfo = new ImageViewCreateInfo
        {
            SType = StructureType.ImageViewCreateInfo,
            Image = image,
            ViewType = type,
            Format = format,
            SubresourceRange = new ImageSubresourceRange
            {
                AspectMask = aspect,
                LevelCount = 1,
                LayerCount = 1
            }
        };

        Api.CreateImageView(Handle, in createInfo, null, out var view).ThrowIfFailed("vkCreateImageView");

        return view;
    }

    internal void SetName(ObjectType type, ulong handle, string name) => instance.SetName(Handle, type, handle, name);

    protected override BufferHandle CreateBuffer(ReadOnlySpan<byte> data, string name)
    {
        if (data.IsEmpty)
        {
            throw new ArgumentException($"'{name}' has no data.");
        }

        var buffer = memory.CreateBuffer(
            (ulong)data.Length,
            ShaderBufferUsage | BufferUsageFlags.TransferDstBit,
            MemoryPropertyFlags.DeviceLocalBit);

        SetName(ObjectType.Buffer, buffer.Handle.Handle, name);
        BeginUploads().Upload(data, buffer.Handle);

        return AddBuffer(buffer);
    }

    protected override Span<byte> AllocateFrameMemory(
        ulong size,
        uint stride,
        out BufferHandle buffer,
        out ulong offset)
    {
        if (!IsRecording)
        {
            throw new InvalidOperationException("Frame data can only be allocated while a frame is recorded.");
        }

        if (!CurrentFrame.FrameData.TryAllocate(size, stride, out var bytes, out offset))
        {
            throw new InvalidOperationException($"The frame needs more than {FrameDataCapacity} bytes of frame data.");
        }

        buffer = CurrentFrame.FrameDataHandle;

        return bytes;
    }

    private TextureHandle CreateTarget(
        in TextureDescription description,
        ImageUsageFlags usage,
        ImageAspectFlags aspect,
        string name)
    {
        // The descriptors only hold textures with one sample per pixel.
        var isSampled = description.SampleCount == SampleCount.One;
        var handle = CreateImage(
            description, isSampled ? usage | ImageUsageFlags.SampledBit : usage, aspect, name);

        if (isSampled)
        {
            descriptors.SetTexture(handle.Index, Textures.Get(handle.Index, handle.Generation).View);
        }

        return handle;
    }

    private TextureHandle CreateImage(
        in TextureDescription description,
        ImageUsageFlags usage,
        ImageAspectFlags aspect,
        string name) => CreateImage(
        new ImageCreateInfo
        {
            ImageType = ImageType.Type2D,
            Format = description.Format.ToVulkan(),
            Extent = new Extent3D(description.Width, description.Height, 1),
            Samples = description.SampleCount.ToVulkan(),
            Usage = usage
        },
        ImageViewType.Type2D,
        aspect,
        name);

    /// <param name="description">The settings that differ between images.</param>
    /// <param name="viewType">The type that matches the image.</param>
    /// <param name="aspect">Colors or depth.</param>
    /// <param name="name">Shown in validation messages and graphics debuggers.</param>
    private TextureHandle CreateImage(
        in ImageCreateInfo description,
        ImageViewType viewType,
        ImageAspectFlags aspect,
        string name)
    {
        var imageInfo = description with
        {
            SType = StructureType.ImageCreateInfo,
            MipLevels = 1,
            ArrayLayers = 1,
            Tiling = ImageTiling.Optimal
        };

        var image = memory.CreateImage(in imageInfo, out var allocation);
        SetName(ObjectType.Image, image.Handle, name);

        var extent = new Extent2D(imageInfo.Extent.Width, imageInfo.Extent.Height);
        var view = CreateImageView(image, imageInfo.Format, aspect, viewType);
        var (index, generation) = Textures.Add(new VulkanTexture(image, view, extent, aspect, allocation));

        return new TextureHandle(index, generation);
    }

    private FrameContext CreateFrameContext(int index)
    {
        var commands = new TransientCommandBuffer(Api, Handle, queueFamily);
        SetName(ObjectType.CommandBuffer, (ulong)commands.Handle.Handle, $"Frame commands {index}");

        var timer = new GpuTimer(this, queueFamily, commands.Handle);
        SetName(ObjectType.QueryPool, timer.Handle, $"Pass times {index}");

        var uploader = new Uploader(Api, Handle, Queue, queueFamily, memory);
        SetName(ObjectType.CommandBuffer, (ulong)uploader.CommandBuffer.Handle, $"Upload commands {index}");

        var frameData = new MappedBuffer(
            memory, FrameDataCapacity, ShaderBufferUsage, MemoryPropertyFlags.DeviceLocalBit);
        SetName(ObjectType.Buffer, frameData.Buffer.Handle.Handle, $"Frame data {index}");

        return new FrameContext(
            commands,
            new VulkanCommandList(Api, commands.Handle, descriptors, timer, buffers, Textures, pipelines),
            timer,
            CreateBinarySemaphore($"Image available {index}"),
            uploader,
            frameData,
            AddBuffer(frameData.Buffer));
    }

    private PipelineHandle AddPipeline(PipelineBindPoint bindPoint, string name, Pipeline pipeline)
    {
        SetName(ObjectType.Pipeline, pipeline.Handle, name);
        var (index, generation) = pipelines.Add(new VulkanPipeline(pipeline, bindPoint));

        return new PipelineHandle(index, generation);
    }

    private BufferHandle AddBuffer(in VulkanBuffer buffer)
    {
        var (index, generation) = buffers.Add(buffer);
        descriptors.SetBuffer(index, buffer.Handle);

        return new BufferHandle(index, generation);
    }

    private void SetErrorTexture(uint index)
    {
        descriptors.SetTexture(index, Textures.Get(errorTexture.Index, errorTexture.Generation).View);
    }

    private Semaphore CreateSemaphore(SemaphoreType type, string name)
    {
        var typeInfo = new SemaphoreTypeCreateInfo
        {
            SType = StructureType.SemaphoreTypeCreateInfo,
            SemaphoreType = type
        };

        var createInfo = new SemaphoreCreateInfo
        {
            SType = StructureType.SemaphoreCreateInfo,
            PNext = &typeInfo
        };

        Api.CreateSemaphore(Handle, in createInfo, null, out var semaphore).ThrowIfFailed("vkCreateSemaphore");
        SetName(ObjectType.Semaphore, semaphore.Handle, name);

        return semaphore;
    }

    /// <summary>Uploads can be recorded at any time and run in front of the frame that ends next.</summary>
    private Uploader BeginUploads()
    {
        var uploader = CurrentFrame.Uploader;

        if (!uploader.IsRecording)
        {
            WaitForFrameContext();
            uploader.Begin();
        }

        return uploader;
    }

    /// <summary>Waits until the GPU has finished the frame that used the current context before.</summary>
    /// <returns>The number of that frame.</returns>
    private ulong WaitForFrameContext()
    {
        var finishedFrame = frameNumber > FramesInFlight ? frameNumber - FramesInFlight : 0;
        var semaphore = frameTimeline;

        var waitInfo = new SemaphoreWaitInfo
        {
            SType = StructureType.SemaphoreWaitInfo,
            SemaphoreCount = 1,
            PSemaphores = &semaphore,
            PValues = &finishedFrame
        };

        Api.WaitSemaphores(Handle, in waitInfo, ulong.MaxValue).ThrowIfFailed("vkWaitSemaphores");

        return finishedFrame;
    }

    private void Submit(FrameContext frame, Semaphore renderFinished)
    {
        var commandInfos = stackalloc CommandBufferSubmitInfo[2];
        var commandInfoCount = 0u;

        if (frame.Uploader.IsRecording)
        {
            frame.Uploader.End();
            commandInfos[commandInfoCount++] = CreateSubmitInfo(frame.Uploader.CommandBuffer);
        }

        commandInfos[commandInfoCount++] = CreateSubmitInfo(frame.Commands.Handle);

        var waitInfo = new SemaphoreSubmitInfo
        {
            SType = StructureType.SemaphoreSubmitInfo,
            Semaphore = frame.ImageAvailable,
            StageMask = PipelineStageFlags2.ColorAttachmentOutputBit
        };

        var signalInfos = stackalloc SemaphoreSubmitInfo[]
        {
            new SemaphoreSubmitInfo
            {
                SType = StructureType.SemaphoreSubmitInfo,
                Semaphore = renderFinished,
                StageMask = PipelineStageFlags2.AllCommandsBit
            },
            new SemaphoreSubmitInfo
            {
                SType = StructureType.SemaphoreSubmitInfo,
                Semaphore = frameTimeline,
                Value = frameNumber,
                StageMask = PipelineStageFlags2.AllCommandsBit
            }
        };

        var submitInfo = new SubmitInfo2
        {
            SType = StructureType.SubmitInfo2,
            WaitSemaphoreInfoCount = 1,
            PWaitSemaphoreInfos = &waitInfo,
            CommandBufferInfoCount = commandInfoCount,
            PCommandBufferInfos = commandInfos,
            SignalSemaphoreInfoCount = 2,
            PSignalSemaphoreInfos = signalInfos
        };

        Api.QueueSubmit2(Queue, 1, in submitInfo, default).ThrowIfFailed("vkQueueSubmit2");
    }

    private static CommandBufferSubmitInfo CreateSubmitInfo(CommandBuffer commandBuffer) => new()
    {
        SType = StructureType.CommandBufferSubmitInfo,
        CommandBuffer = commandBuffer
    };

    private void DestroyAfterCurrentFrame(ResourceKind kind, uint index)
    {
        retiredResources.Enqueue(new RetiredResource(kind, index), lastFrame: frameNumber);
    }

    private void DestroyRetiredResources(ulong finishedFrame)
    {
        while (retiredResources.TryDequeue(finishedFrame, out var resource))
        {
            switch (resource.Kind)
            {
                case ResourceKind.Buffer:
                    memory.Destroy(buffers.Release(resource.Index));
                    break;

                case ResourceKind.Texture:
                    DestroyTexture(resource.Index);
                    break;

                case ResourceKind.Sampler:
                    Api.DestroySampler(Handle, samplers.Release(resource.Index), null);
                    break;

                case ResourceKind.Shader:
                    Api.DestroyShaderModule(Handle, shaders.Release(resource.Index), null);
                    break;

                case ResourceKind.Pipeline:
                    Api.DestroyPipeline(Handle, pipelines.Release(resource.Index).Handle, null);
                    break;

                default:
                    throw new InvalidOperationException($"Unknown resource kind {resource.Kind}.");
            }
        }
    }

    private void DestroyTexture(uint index)
    {
        SetErrorTexture(index);

        var texture = Textures.Release(index);
        Api.DestroyImageView(Handle, texture.View, null);
        memory.Destroy(texture.Image, texture.Allocation);
    }

    private enum ResourceKind
    {
        Buffer,
        Texture,
        Sampler,
        Shader,
        Pipeline
    }

    private readonly record struct RetiredResource(ResourceKind Kind, uint Index);
}
