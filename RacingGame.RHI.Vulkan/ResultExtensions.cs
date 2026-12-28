using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal static class ResultExtensions
{
    public static void ThrowIfFailed(this Result result, string function)
    {
        if (result != Result.Success)
        {
            throw new VulkanException(function, result);
        }
    }
}
