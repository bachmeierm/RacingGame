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
                !RequiredFeatures.AreSupported(api, device) ||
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
            "No GPU supports Vulkan 1.3 with all features listed in RequiredFeatures.");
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
