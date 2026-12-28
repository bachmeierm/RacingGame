using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;
using Semaphore = Silk.NET.Vulkan.Semaphore;

namespace RacingGame.RHI.Vulkan;

internal sealed unsafe class VulkanSwapchain : Swapchain
{
    private readonly VulkanDevice device;
    private readonly KhrSwapchain extension;
    private readonly SurfaceFormatKHR format;

    private SwapchainKHR handle;
    private Extent2D extent;
    private TextureHandle[] backBuffers = [];

    // One per image instead of one per frame: only acquiring the image again proves that its last present has
    // finished waiting on the semaphore.
    private Semaphore[] renderFinished = [];

    private uint currentImage;
    private bool isOutdated = true;

    public VulkanSwapchain(VulkanDevice device, uint width, uint height)
    {
        this.device = device;

        if (!device.Api.TryGetDeviceExtension(device.Instance, device.Handle, out extension))
        {
            throw new NotSupportedException($"{KhrSwapchain.ExtensionName} is not available.");
        }

        format = ChooseFormat();
        Resize(width, height);
    }

    public override uint Width => extent.Width;

    public override uint Height => extent.Height;

    public TextureHandle CurrentBackBuffer => backBuffers[currentImage];

    public Semaphore CurrentRenderFinished => renderFinished[currentImage];

    public override void Resize(uint width, uint height)
    {
        if (device.IsRecording)
        {
            throw new InvalidOperationException("The swapchain cannot be resized while a frame is recorded.");
        }

        if (!isOutdated && width == extent.Width && height == extent.Height)
        {
            return;
        }

        device.SurfaceExtension
            .GetPhysicalDeviceSurfaceCapabilities(device.PhysicalDevice, device.Surface, out var capabilities)
            .ThrowIfFailed("vkGetPhysicalDeviceSurfaceCapabilitiesKHR");

        var newExtent = ChooseExtent(capabilities, width, height);

        // A minimized window has no area and cannot have a swapchain.
        if (newExtent.Width == 0 || newExtent.Height == 0)
        {
            isOutdated = true;
            return;
        }

        device.WaitIdle();

        var oldHandle = handle;
        handle = CreateSwapchain(capabilities, newExtent, oldHandle);
        extent = newExtent;

        DestroyImages();
        extension.DestroySwapchain(device.Handle, oldHandle, null);
        CreateImages();

        isOutdated = false;
    }

    /// <returns>False if the swapchain must be resized first. The semaphore is not used in that case.</returns>
    public bool TryAcquire(Semaphore imageAvailable)
    {
        if (isOutdated)
        {
            return false;
        }

        var result = extension.AcquireNextImage(
            device.Handle, handle, ulong.MaxValue, imageAvailable, default, ref currentImage);

        switch (result)
        {
            case Result.Success:
                return true;

            // The image was acquired and has to be presented, the swapchain is replaced afterwards.
            case Result.SuboptimalKhr:
                isOutdated = true;
                return true;

            case Result.ErrorOutOfDateKhr:
                isOutdated = true;
                return false;

            default:
                throw new VulkanException("vkAcquireNextImageKHR", result);
        }
    }

    public void Present()
    {
        var swapchain = handle;
        var waitSemaphore = CurrentRenderFinished;
        var imageIndex = currentImage;

        var presentInfo = new PresentInfoKHR
        {
            SType = StructureType.PresentInfoKhr,
            WaitSemaphoreCount = 1,
            PWaitSemaphores = &waitSemaphore,
            SwapchainCount = 1,
            PSwapchains = &swapchain,
            PImageIndices = &imageIndex
        };

        var result = extension.QueuePresent(device.Queue, in presentInfo);

        if (result is Result.SuboptimalKhr or Result.ErrorOutOfDateKhr)
        {
            isOutdated = true;
            return;
        }

        result.ThrowIfFailed("vkQueuePresentKHR");
    }

    public override void Dispose()
    {
        device.WaitIdle();
        DestroyImages();
        extension.DestroySwapchain(device.Handle, handle, null);
        extension.Dispose();
    }

    private static Extent2D ChooseExtent(in SurfaceCapabilitiesKHR capabilities, uint width, uint height)
    {
        // The special value means that the swapchain determines the size of the surface.
        if (capabilities.CurrentExtent.Width != uint.MaxValue)
        {
            return capabilities.CurrentExtent;
        }

        return new Extent2D(
            Math.Clamp(width, capabilities.MinImageExtent.Width, capabilities.MaxImageExtent.Width),
            Math.Clamp(height, capabilities.MinImageExtent.Height, capabilities.MaxImageExtent.Height));
    }

    private SurfaceFormatKHR ChooseFormat()
    {
        uint count = 0;
        device.SurfaceExtension.GetPhysicalDeviceSurfaceFormats(device.PhysicalDevice, device.Surface, ref count, null)
            .ThrowIfFailed("vkGetPhysicalDeviceSurfaceFormatsKHR");

        var formats = new SurfaceFormatKHR[count];

        fixed (SurfaceFormatKHR* pointer = formats)
        {
            device.SurfaceExtension
                .GetPhysicalDeviceSurfaceFormats(device.PhysicalDevice, device.Surface, ref count, pointer)
                .ThrowIfFailed("vkGetPhysicalDeviceSurfaceFormatsKHR");
        }

        foreach (var candidate in formats)
        {
            if (candidate.Format is Format.B8G8R8A8Srgb or Format.R8G8B8A8Srgb &&
                candidate.ColorSpace == ColorSpaceKHR.SpaceSrgbNonlinearKhr)
            {
                return candidate;
            }
        }

        throw new NotSupportedException("The window surface does not support an 8 bit sRGB format.");
    }

    private SwapchainKHR CreateSwapchain(in SurfaceCapabilitiesKHR capabilities, Extent2D size, SwapchainKHR oldHandle)
    {
        // One more than the minimum, so that acquiring does not wait for the presentation engine.
        var imageCount = capabilities.MinImageCount + 1;

        if (capabilities.MaxImageCount > 0)
        {
            imageCount = Math.Min(imageCount, capabilities.MaxImageCount);
        }

        var createInfo = new SwapchainCreateInfoKHR
        {
            SType = StructureType.SwapchainCreateInfoKhr,
            Surface = device.Surface,
            MinImageCount = imageCount,
            ImageFormat = format.Format,
            ImageColorSpace = format.ColorSpace,
            ImageExtent = size,
            ImageArrayLayers = 1,
            ImageUsage = ImageUsageFlags.ColorAttachmentBit,
            ImageSharingMode = SharingMode.Exclusive,
            PreTransform = capabilities.CurrentTransform,
            CompositeAlpha = CompositeAlphaFlagsKHR.OpaqueBitKhr,
            // The only mode every GPU supports. Synchronizes with the display and never tears.
            PresentMode = PresentModeKHR.FifoKhr,
            Clipped = true,
            OldSwapchain = oldHandle
        };

        extension.CreateSwapchain(device.Handle, in createInfo, null, out var swapchain)
            .ThrowIfFailed("vkCreateSwapchainKHR");

        return swapchain;
    }

    private void CreateImages()
    {
        uint count = 0;
        extension.GetSwapchainImages(device.Handle, handle, ref count, null).ThrowIfFailed("vkGetSwapchainImagesKHR");

        var images = new Image[count];

        fixed (Image* pointer = images)
        {
            extension.GetSwapchainImages(device.Handle, handle, ref count, pointer)
                .ThrowIfFailed("vkGetSwapchainImagesKHR");
        }

        backBuffers = new TextureHandle[count];
        renderFinished = new Semaphore[count];

        for (var i = 0; i < count; i++)
        {
            device.SetName(ObjectType.Image, images[i].Handle, $"Back buffer {i}");

            var (index, generation) = device.Textures.Add(new VulkanTexture(images[i], CreateView(images[i]), extent));
            backBuffers[i] = new TextureHandle(index, generation);
            renderFinished[i] = device.CreateBinarySemaphore($"Render finished {i}");
        }
    }

    private ImageView CreateView(Image image)
    {
        var createInfo = new ImageViewCreateInfo
        {
            SType = StructureType.ImageViewCreateInfo,
            Image = image,
            ViewType = ImageViewType.Type2D,
            Format = format.Format,
            SubresourceRange = new ImageSubresourceRange
            {
                AspectMask = ImageAspectFlags.ColorBit,
                LevelCount = 1,
                LayerCount = 1
            }
        };

        device.Api.CreateImageView(device.Handle, in createInfo, null, out var view)
            .ThrowIfFailed("vkCreateImageView");

        return view;
    }

    /// <summary>Destroys what belongs to the images. The swapchain owns the images themselves.</summary>
    private void DestroyImages()
    {
        for (var i = 0; i < backBuffers.Length; i++)
        {
            device.Textures.Retire(backBuffers[i].Index, backBuffers[i].Generation);
            var texture = device.Textures.Release(backBuffers[i].Index);
            device.Api.DestroyImageView(device.Handle, texture.View, null);
            device.Api.DestroySemaphore(device.Handle, renderFinished[i], null);
        }
    }
}
