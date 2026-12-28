using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal static class SampleCountMapping
{
    public static SampleCountFlags ToVulkan(this SampleCount count) => count switch
    {
        SampleCount.One => SampleCountFlags.Count1Bit,
        SampleCount.Two => SampleCountFlags.Count2Bit,
        SampleCount.Four => SampleCountFlags.Count4Bit,
        SampleCount.Eight => SampleCountFlags.Count8Bit,
        _ => throw new ArgumentOutOfRangeException(nameof(count), count, message: null)
    };

    /// <returns>The highest count that color and depth targets support together.</returns>
    public static SampleCount GetMaximum(in PhysicalDeviceLimits limits)
    {
        var supported = limits.FramebufferColorSampleCounts & limits.FramebufferDepthSampleCounts;

        for (var count = SampleCount.Eight; count > SampleCount.One; count--)
        {
            if ((supported & count.ToVulkan()) != 0)
            {
                return count;
            }
        }

        return SampleCount.One;
    }
}
