using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.KHR;

namespace RacingGame.RHI.Vulkan;

/// <summary>The optional Vulkan features the backend relies on. Both methods must list the same ones.</summary>
internal static unsafe class RequiredFeatures
{
    public static bool AreSupported(Vk api, PhysicalDevice physicalDevice)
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

        api.GetPhysicalDeviceFeatures2(physicalDevice, &features);

        return features.Features.ShaderSampledImageArrayDynamicIndexing &&
               features.Features.ShaderStorageBufferArrayDynamicIndexing &&
               features.Features.ShaderStorageImageArrayDynamicIndexing &&
               features12.TimelineSemaphore &&
               features12.ScalarBlockLayout &&
               features12.RuntimeDescriptorArray &&
               features12.DescriptorBindingPartiallyBound &&
               features12.DescriptorBindingSampledImageUpdateAfterBind &&
               features12.DescriptorBindingStorageImageUpdateAfterBind &&
               features12.DescriptorBindingStorageBufferUpdateAfterBind &&
               features12.DescriptorBindingUpdateUnusedWhilePending &&
               features13.DynamicRendering &&
               features13.Synchronization2;
    }

    public static Device CreateDevice(Vk api, PhysicalDevice physicalDevice, uint queueFamily)
    {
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
            TimelineSemaphore = true,
            ScalarBlockLayout = true,
            RuntimeDescriptorArray = true,
            DescriptorBindingPartiallyBound = true,
            DescriptorBindingSampledImageUpdateAfterBind = true,
            DescriptorBindingStorageImageUpdateAfterBind = true,
            DescriptorBindingStorageBufferUpdateAfterBind = true,
            DescriptorBindingUpdateUnusedWhilePending = true
        };

        var features = new PhysicalDeviceFeatures
        {
            ShaderSampledImageArrayDynamicIndexing = true,
            ShaderStorageBufferArrayDynamicIndexing = true,
            ShaderStorageImageArrayDynamicIndexing = true
        };

        var priority = 1f;

        var queueInfo = new DeviceQueueCreateInfo
        {
            SType = StructureType.DeviceQueueCreateInfo,
            QueueFamilyIndex = queueFamily,
            QueueCount = 1,
            PQueuePriorities = &priority
        };

        var swapchainExtension = (byte*)SilkMarshal.StringToPtr(KhrSwapchain.ExtensionName);

        var createInfo = new DeviceCreateInfo
        {
            SType = StructureType.DeviceCreateInfo,
            PNext = &features12,
            QueueCreateInfoCount = 1,
            PQueueCreateInfos = &queueInfo,
            EnabledExtensionCount = 1,
            PpEnabledExtensionNames = &swapchainExtension,
            PEnabledFeatures = &features
        };

        var result = api.CreateDevice(physicalDevice, in createInfo, null, out var device);
        SilkMarshal.Free((nint)swapchainExtension);
        result.ThrowIfFailed("vkCreateDevice");

        return device;
    }
}
