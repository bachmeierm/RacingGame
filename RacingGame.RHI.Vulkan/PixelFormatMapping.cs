using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal static class PixelFormatMapping
{
    public static Format ToVulkan(this PixelFormat format) => format switch
    {
        PixelFormat.Rgba8Srgb => Format.R8G8B8A8Srgb,
        PixelFormat.Bgra8Srgb => Format.B8G8R8A8Srgb,
        PixelFormat.Depth32Float => Format.D32Sfloat,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, message: null)
    };

    public static uint GetBytesPerPixel(this PixelFormat format) => format switch
    {
        PixelFormat.Rgba8Srgb or PixelFormat.Bgra8Srgb or PixelFormat.Depth32Float => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, message: null)
    };
}
