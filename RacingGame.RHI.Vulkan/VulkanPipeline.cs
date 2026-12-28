using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal readonly record struct VulkanPipeline(Pipeline Handle, PipelineBindPoint BindPoint);
