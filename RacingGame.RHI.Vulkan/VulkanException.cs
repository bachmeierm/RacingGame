using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

public sealed class VulkanException : Exception
{
    internal VulkanException(string function, Result result)
        : base($"{function} failed with {result}.")
    {
    }
}
