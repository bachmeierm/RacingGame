using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

namespace RacingGame.RHI.Vulkan;

/// <param name="Device">The chosen GPU.</param>
/// <param name="QueueFamily">A queue family that can render and present.</param>
internal readonly record struct PhysicalDeviceSelection(PhysicalDevice Device, uint QueueFamily)
{
    /// <summary>Picks the first suitable GPU and prefers discrete ones.</summary>
    public static unsafe PhysicalDeviceSelection Select(
        Vk api,
        Instance instance,
        KhrSurface surfaceExtension,
        SurfaceKHR surface)
    {
        uint count = 0;
        api.EnumeratePhysicalDevices(instance, ref count, null).ThrowIfFailed("vkEnumeratePhysicalDevices");

        var devices = new PhysicalDevice[count];

        fixed (PhysicalDevice* pointer = devices)
        {
            api.EnumeratePhysicalDevices(instance, ref count, pointer).ThrowIfFailed("vkEnumeratePhysicalDevices");
        }

        PhysicalDeviceSelection? fallback = null;

        foreach (var device in devices)
        {
            api.GetPhysicalDeviceProperties(device, out var properties);

            if (properties.ApiVersion < Vk.Version13 ||
                !SupportsRequiredFeatures(api, device) ||
                FindQueueFamily(api, device, surfaceExtension, surface) is not { } queueFamily)
            {
                continue;
            }

            var selection = new PhysicalDeviceSelection(device, queueFamily);

            if (properties.DeviceType == PhysicalDeviceType.DiscreteGpu)
            {
                return selection;
            }

            fallback ??= selection;
        }

        return fallback ?? throw new NotSupportedException(
            "No GPU supports Vulkan 1.3 with timeline semaphores, dynamic rendering and synchronization2.");
    }

    private static unsafe bool SupportsRequiredFeatures(Vk api, PhysicalDevice device)
    {
        var features13 = new PhysicalDeviceVulkan13Features
        {
            SType = StructureType.PhysicalDeviceVulkan13Features
        };

        var features12 = new PhysicalDeviceVulkan12Features
        {
            SType = StructureType.PhysicalDeviceVulkan12Features,
            PNext = &features13
        };

        var features = new PhysicalDeviceFeatures2
        {
            SType = StructureType.PhysicalDeviceFeatures2,
            PNext = &features12
        };

        api.GetPhysicalDeviceFeatures2(device, &features);

        return features12.TimelineSemaphore && features13.DynamicRendering && features13.Synchronization2;
    }

    private static unsafe uint? FindQueueFamily(
        Vk api,
        PhysicalDevice device,
        KhrSurface surfaceExtension,
        SurfaceKHR surface)
    {
        uint count = 0;
        api.GetPhysicalDeviceQueueFamilyProperties(device, ref count, null);

        var families = new QueueFamilyProperties[count];

        fixed (QueueFamilyProperties* pointer = families)
        {
            api.GetPhysicalDeviceQueueFamilyProperties(device, ref count, pointer);
        }

        for (uint i = 0; i < count; i++)
        {
            surfaceExtension.GetPhysicalDeviceSurfaceSupport(device, i, surface, out var canPresent)
                .ThrowIfFailed("vkGetPhysicalDeviceSurfaceSupportKHR");

            if (canPresent && (families[i].QueueFlags & QueueFlags.GraphicsBit) != 0)
            {
                return i;
            }
        }

        return null;
    }
}
