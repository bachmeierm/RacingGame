using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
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
    /// <param name="validateShaders">Also checks on the GPU what the shaders access, which is very slow.</param>
    public VulkanInstance(IVkSurface surface, Action<string>? onValidationMessage, bool validateShaders)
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
        Handle = CreateInstance(Api, surface, validate, validateShaders, &messengerInfo);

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

        // Encoded on the stack, because resources are also named while the game streams them in.
        var capacity = Encoding.UTF8.GetMaxByteCount(name.Length) + 1;
        var nameBytes = stackalloc byte[capacity];
        var length = Encoding.UTF8.GetBytes(name, new Span<byte>(nameBytes, capacity));
        nameBytes[length] = 0;

        var nameInfo = new DebugUtilsObjectNameInfoEXT
        {
            SType = StructureType.DebugUtilsObjectNameInfoExt,
            ObjectType = type,
            ObjectHandle = handle,
            PObjectName = nameBytes
        };

        debugUtils.SetDebugUtilsObjectName(device, in nameInfo).ThrowIfFailed("vkSetDebugUtilsObjectNameEXT");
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
        bool validateShaders,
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
        var shaderAccessSetting = (byte*)SilkMarshal.StringToPtr("gpuav_enable");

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
        Bool32 checksShaders = validateShaders;

        // Bindless indices are only known to the shaders, so invalid ones can only be found on the GPU.
        var settings = stackalloc LayerSettingEXT[]
        {
            new LayerSettingEXT(layerName, synchronizationSetting, LayerSettingTypeEXT.Bool32Ext, 1, &enabled),
            new LayerSettingEXT(layerName, shaderAccessSetting, LayerSettingTypeEXT.Bool32Ext, 1, &checksShaders)
        };

        var layerSettings = new LayerSettingsCreateInfoEXT
        {
            SType = StructureType.LayerSettingsCreateInfoExt,
            SettingCount = 2,
            PSettings = settings,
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
        SilkMarshal.Free((nint)shaderAccessSetting);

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
        // The layer comments on its own setup when shader validation is on. Neither message is about our code.
        if (SilkMarshal.PtrToString((nint)data->PMessageIdName) is
            "VALIDATION-SETTINGS" or "WARNING-Setting-Limit-Adjusted")
        {
            return false;
        }

        var handler = (Action<string>)GCHandle.FromIntPtr((nint)userData).Target!;
        handler(SilkMarshal.PtrToString((nint)data->PMessage) ?? string.Empty);

        return false;
    }
}
