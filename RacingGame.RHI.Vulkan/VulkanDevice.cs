using Silk.NET.Core.Contexts;
using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace RacingGame.RHI.Vulkan;

public sealed unsafe class VulkanDevice : GraphicsDevice
{
    private const int FramesInFlight = 2;
    private const int TextureCapacity = 4096;

    private readonly VulkanInstance instance;
    private readonly VulkanCommandList[] commandLists = new VulkanCommandList[FramesInFlight];
    private readonly Semaphore[] imageAvailable = new Semaphore[FramesInFlight];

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
    public VulkanDevice(IVkSurface surface, Action<string>? onValidationMessage = null)
    {
        instance = new VulkanInstance(surface, onValidationMessage);

        if (!Api.TryGetInstanceExtension(Instance, out KhrSurface surfaceExtension))
        {
            throw new NotSupportedException($"{KhrSurface.ExtensionName} is not available.");
        }

        SurfaceExtension = surfaceExtension;
        Surface = new SurfaceKHR(surface.Create<AllocationCallbacks>(Instance.ToHandle(), null).Handle);

        (PhysicalDevice, var queueFamily) =
            PhysicalDeviceSelection.Select(Api, Instance, SurfaceExtension, Surface);

        Handle = CreateDevice(Api, PhysicalDevice, queueFamily);
        Api.GetDeviceQueue(Handle, queueFamily, 0, out var queue);
        Queue = queue;

        frameTimeline = CreateSemaphore(SemaphoreType.Timeline, "Frame timeline");

        for (var i = 0; i < FramesInFlight; i++)
        {
            commandLists[i] = new VulkanCommandList(Api, Handle, queueFamily, Textures);
            imageAvailable[i] = CreateBinarySemaphore($"Image available {i}");
            SetName(ObjectType.CommandBuffer, (ulong)commandLists[i].Buffer.Handle, $"Frame commands {i}");
        }
    }

    internal Vk Api => instance.Api;

    internal Instance Instance => instance.Handle;

    internal KhrSurface SurfaceExtension { get; }

    internal SurfaceKHR Surface { get; }

    internal PhysicalDevice PhysicalDevice { get; }

    internal Device Handle { get; }

    internal Queue Queue { get; }

    internal HandlePool<VulkanTexture> Textures { get; } = new(TextureCapacity);

    internal bool IsRecording => frameSwapchain != null;

    private int FrameSlot => (int)(frameNumber % FramesInFlight);

    public override Swapchain CreateSwapchain(uint width, uint height) => new VulkanSwapchain(this, width, height);

    public override bool TryBeginFrame(Swapchain swapchain, out Frame frame)
    {
        if (IsRecording)
        {
            throw new InvalidOperationException("The previous frame has not ended.");
        }

        var vulkanSwapchain = (VulkanSwapchain)swapchain;

        // The frame that used this slot before must be finished before its command pool and semaphore are reused.
        WaitForFrame(frameNumber > FramesInFlight ? frameNumber - FramesInFlight : 0);

        if (!vulkanSwapchain.TryAcquire(imageAvailable[FrameSlot]))
        {
            frame = default;
            return false;
        }

        frameSwapchain = vulkanSwapchain;

        var commandList = commandLists[FrameSlot];
        commandList.Begin();
        frame = new Frame(commandList, vulkanSwapchain.CurrentBackBuffer);

        return true;
    }

    public override void EndFrame()
    {
        if (frameSwapchain == null)
        {
            throw new InvalidOperationException("No frame has begun.");
        }

        commandLists[FrameSlot].End();
        Submit(frameSwapchain.CurrentRenderFinished);
        frameSwapchain.Present();

        frameSwapchain = null;
        frameNumber++;
    }

    public override void Dispose()
    {
        WaitIdle();

        for (var i = 0; i < FramesInFlight; i++)
        {
            commandLists[i].Dispose();
            Api.DestroySemaphore(Handle, imageAvailable[i], null);
        }

        Api.DestroySemaphore(Handle, frameTimeline, null);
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

    internal void SetName(ObjectType type, ulong handle, string name) => instance.SetName(Handle, type, handle, name);

    private static Device CreateDevice(Vk api, PhysicalDevice physicalDevice, uint queueFamily)
    {
        var priority = 1f;

        var queueInfo = new DeviceQueueCreateInfo
        {
            SType = StructureType.DeviceQueueCreateInfo,
            QueueFamilyIndex = queueFamily,
            QueueCount = 1,
            PQueuePriorities = &priority
        };

        // Must match PhysicalDeviceSelection.SupportsRequiredFeatures.
        var features13 = new PhysicalDeviceVulkan13Features
        {
            SType = StructureType.PhysicalDeviceVulkan13Features,
            DynamicRendering = true,
            Synchronization2 = true
        };

        var features12 = new PhysicalDeviceVulkan12Features
        {
            SType = StructureType.PhysicalDeviceVulkan12Features,
            PNext = &features13,
            TimelineSemaphore = true
        };

        var swapchainExtension = (byte*)SilkMarshal.StringToPtr(KhrSwapchain.ExtensionName);

        var createInfo = new DeviceCreateInfo
        {
            SType = StructureType.DeviceCreateInfo,
            PNext = &features12,
            QueueCreateInfoCount = 1,
            PQueueCreateInfos = &queueInfo,
            EnabledExtensionCount = 1,
            PpEnabledExtensionNames = &swapchainExtension
        };

        var result = api.CreateDevice(physicalDevice, in createInfo, null, out var device);
        SilkMarshal.Free((nint)swapchainExtension);
        result.ThrowIfFailed("vkCreateDevice");

        return device;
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

    private void WaitForFrame(ulong number)
    {
        var semaphore = frameTimeline;

        var waitInfo = new SemaphoreWaitInfo
        {
            SType = StructureType.SemaphoreWaitInfo,
            SemaphoreCount = 1,
            PSemaphores = &semaphore,
            PValues = &number
        };

        Api.WaitSemaphores(Handle, in waitInfo, ulong.MaxValue).ThrowIfFailed("vkWaitSemaphores");
    }

    private void Submit(Semaphore renderFinished)
    {
        var commandInfo = new CommandBufferSubmitInfo
        {
            SType = StructureType.CommandBufferSubmitInfo,
            CommandBuffer = commandLists[FrameSlot].Buffer
        };

        var waitInfo = new SemaphoreSubmitInfo
        {
            SType = StructureType.SemaphoreSubmitInfo,
            Semaphore = imageAvailable[FrameSlot],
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
            CommandBufferInfoCount = 1,
            PCommandBufferInfos = &commandInfo,
            SignalSemaphoreInfoCount = 2,
            PSignalSemaphoreInfos = signalInfos
        };

        Api.QueueSubmit2(Queue, 1, in submitInfo, default).ThrowIfFailed("vkQueueSubmit2");
    }
}
