using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Silk.NET.Core;
using Silk.NET.Core.Contexts;
using Silk.NET.Core.Native;
using Silk.NET.Vulkan;
using Silk.NET.Vulkan.Extensions.EXT;

namespace RacingGame.RHI.Vulkan;

/// <summary>Owns the Vulkan instance and, if requested, the validation layer with its message callback.</summary>
internal sealed unsafe class VulkanInstance : IDisposable
{
    private const string ValidationLayer = "VK_LAYER_KHRONOS_validation";

    private readonly ExtDebugUtils? debugUtils;
    private readonly DebugUtilsMessengerEXT messenger;
    private GCHandle messageHandler;

    /// <param name="surface">Names the instance extensions that the window needs.</param>
    /// <param name="onValidationMessage">Receives warnings and errors. Validation is off if this is null.</param>
    public VulkanInstance(IVkSurface surface, Action<string>? onValidationMessage)
    {
        Api = Vk.GetApi();

        var validate = onValidationMessage != null;

        if (validate && !IsValidationLayerAvailable(Api))
        {
            throw new NotSupportedException($"{ValidationLayer} was not found. Install the Vulkan SDK.");
        }

        if (validate)
        {
            messageHandler = GCHandle.Alloc(onValidationMessage);
        }

        var messengerInfo = CreateMessengerInfo(messageHandler);
        Handle = CreateInstance(Api, surface, validate, &messengerInfo);

        if (validate)
        {
            if (!Api.TryGetInstanceExtension(Handle, out debugUtils))
            {
                throw new NotSupportedException($"{ExtDebugUtils.ExtensionName} is not available.");
            }

            debugUtils!.CreateDebugUtilsMessenger(Handle, in messengerInfo, null, out messenger)
                .ThrowIfFailed("vkCreateDebugUtilsMessengerEXT");
        }
    }

    public Vk Api { get; }

    public Instance Handle { get; }

    /// <summary>Names an object in validation messages and graphics debuggers. Does nothing without validation.</summary>
    public void SetName(Device device, ObjectType type, ulong handle, string name)
    {
        if (debugUtils == null)
        {
            return;
        }

        var namePointer = (byte*)SilkMarshal.StringToPtr(name);

        var nameInfo = new DebugUtilsObjectNameInfoEXT
        {
            SType = StructureType.DebugUtilsObjectNameInfoExt,
            ObjectType = type,
            ObjectHandle = handle,
            PObjectName = namePointer
        };

        var result = debugUtils.SetDebugUtilsObjectName(device, in nameInfo);
        SilkMarshal.Free((nint)namePointer);
        result.ThrowIfFailed("vkSetDebugUtilsObjectNameEXT");
    }

    public void Dispose()
    {
        if (debugUtils != null)
        {
            debugUtils.DestroyDebugUtilsMessenger(Handle, messenger, null);
            debugUtils.Dispose();
        }

        Api.DestroyInstance(Handle, null);
        Api.Dispose();

        // The instance reports messages until it is destroyed.
        if (messageHandler.IsAllocated)
        {
            messageHandler.Free();
        }
    }

    private static Instance CreateInstance(
        Vk api,
        IVkSurface surface,
        bool validate,
        DebugUtilsMessengerCreateInfoEXT* messengerInfo)
    {
        var surfaceExtensions = surface.GetRequiredExtensions(out var surfaceExtensionCount);
        var extensionCount = (int)surfaceExtensionCount;
        var extensions = stackalloc byte*[extensionCount + 1];

        for (var i = 0; i < extensionCount; i++)
        {
            extensions[i] = surfaceExtensions[i];
        }

        var debugUtilsName = (byte*)SilkMarshal.StringToPtr(ExtDebugUtils.ExtensionName);
        var layerName = (byte*)SilkMarshal.StringToPtr(ValidationLayer);
        var synchronizationSetting = (byte*)SilkMarshal.StringToPtr("validate_sync");

        var applicationInfo = new ApplicationInfo
        {
            SType = StructureType.ApplicationInfo,
            ApiVersion = Vk.Version13
        };

        var createInfo = new InstanceCreateInfo
        {
            SType = StructureType.InstanceCreateInfo,
            PApplicationInfo = &applicationInfo
        };

        Bool32 enabled = true;

        var setting = new LayerSettingEXT
        {
            PLayerName = layerName,
            PSettingName = synchronizationSetting,
            Type = LayerSettingTypeEXT.Bool32Ext,
            ValueCount = 1,
            PValues = &enabled
        };

        var layerSettings = new LayerSettingsCreateInfoEXT
        {
            SType = StructureType.LayerSettingsCreateInfoExt,
            SettingCount = 1,
            PSettings = &setting,
            // Reports problems of vkCreateInstance and vkDestroyInstance, which the messenger itself cannot see.
            PNext = messengerInfo
        };

        if (validate)
        {
            extensions[extensionCount++] = debugUtilsName;
            createInfo.EnabledLayerCount = 1;
            createInfo.PpEnabledLayerNames = &layerName;
            createInfo.PNext = &layerSettings;
        }

        createInfo.EnabledExtensionCount = (uint)extensionCount;
        createInfo.PpEnabledExtensionNames = extensions;

        var result = api.CreateInstance(in createInfo, null, out var instance);

        SilkMarshal.Free((nint)debugUtilsName);
        SilkMarshal.Free((nint)layerName);
        SilkMarshal.Free((nint)synchronizationSetting);

        result.ThrowIfFailed("vkCreateInstance");

        return instance;
    }

    private static bool IsValidationLayerAvailable(Vk api)
    {
        uint count = 0;
        api.EnumerateInstanceLayerProperties(ref count, null).ThrowIfFailed("vkEnumerateInstanceLayerProperties");

        var layers = new LayerProperties[count];

        fixed (LayerProperties* pointer = layers)
        {
            api.EnumerateInstanceLayerProperties(ref count, pointer)
                .ThrowIfFailed("vkEnumerateInstanceLayerProperties");

            for (var i = 0; i < count; i++)
            {
                if (SilkMarshal.PtrToString((nint)pointer[i].LayerName) == ValidationLayer)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static DebugUtilsMessengerCreateInfoEXT CreateMessengerInfo(GCHandle messageHandler) => new()
    {
        SType = StructureType.DebugUtilsMessengerCreateInfoExt,
        MessageSeverity = DebugUtilsMessageSeverityFlagsEXT.WarningBitExt |
                          DebugUtilsMessageSeverityFlagsEXT.ErrorBitExt,
        MessageType = DebugUtilsMessageTypeFlagsEXT.ValidationBitExt |
                      DebugUtilsMessageTypeFlagsEXT.PerformanceBitExt,
        PfnUserCallback = new PfnDebugUtilsMessengerCallbackEXT(&OnMessage),
        PUserData = (void*)GCHandle.ToIntPtr(messageHandler)
    };

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static Bool32 OnMessage(
        DebugUtilsMessageSeverityFlagsEXT severity,
        DebugUtilsMessageTypeFlagsEXT types,
        DebugUtilsMessengerCallbackDataEXT* data,
        void* userData)
    {
        var handler = (Action<string>)GCHandle.FromIntPtr((nint)userData).Target!;
        handler(SilkMarshal.PtrToString((nint)data->PMessage) ?? string.Empty);

        return false;
    }
}
