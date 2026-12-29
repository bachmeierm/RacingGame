using Silk.NET.Core.Native;
using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

internal static unsafe class PipelineFactory
{
    private static readonly Format VulkanDepthFormat = PixelFormat.Depth32Float.ToVulkan();

    public static Pipeline CreateComputePipeline(Vk api, Device device, PipelineLayout layout, ShaderModule shader)
    {
        var entryPoint = (byte*)SilkMarshal.StringToPtr("ComputeMain");

        var createInfo = new ComputePipelineCreateInfo
        {
            SType = StructureType.ComputePipelineCreateInfo,
            Stage = new PipelineShaderStageCreateInfo
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.ComputeBit,
                Module = shader,
                PName = entryPoint
            },
            Layout = layout
        };

        var result = api.CreateComputePipelines(device, default, 1, in createInfo, null, out var pipeline);

        SilkMarshal.Free((nint)entryPoint);
        result.ThrowIfFailed("vkCreateComputePipelines");

        return pipeline;
    }

    public static Pipeline CreateGraphicsPipeline(
        Vk api,
        Device device,
        PipelineLayout layout,
        ShaderModule vertexShader,
        ShaderModule? fragmentShader,
        in GraphicsPipelineDescription description)
    {
        var colorFormat = description.ColorFormat?.ToVulkan() ?? Format.Undefined;
        var colorAttachmentCount = description.ColorFormat.HasValue ? 1u : 0u;
        var vertexEntryPoint = (byte*)SilkMarshal.StringToPtr("VertexMain");
        var fragmentEntryPoint = (byte*)SilkMarshal.StringToPtr("FragmentMain");

        var stages = stackalloc PipelineShaderStageCreateInfo[]
        {
            new PipelineShaderStageCreateInfo
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.VertexBit,
                Module = vertexShader,
                PName = vertexEntryPoint
            },
            new PipelineShaderStageCreateInfo
            {
                SType = StructureType.PipelineShaderStageCreateInfo,
                Stage = ShaderStageFlags.FragmentBit,
                Module = fragmentShader.GetValueOrDefault(),
                PName = fragmentEntryPoint
            }
        };

        // Shaders read vertices from storage buffers.
        var vertexInput = new PipelineVertexInputStateCreateInfo
        {
            SType = StructureType.PipelineVertexInputStateCreateInfo
        };

        var inputAssembly = new PipelineInputAssemblyStateCreateInfo
        {
            SType = StructureType.PipelineInputAssemblyStateCreateInfo,
            Topology = PrimitiveTopology.TriangleList
        };

        var viewport = new PipelineViewportStateCreateInfo
        {
            SType = StructureType.PipelineViewportStateCreateInfo,
            ViewportCount = 1,
            ScissorCount = 1
        };

        var rasterization = new PipelineRasterizationStateCreateInfo
        {
            SType = StructureType.PipelineRasterizationStateCreateInfo,
            PolygonMode = PolygonMode.Fill,
            CullMode = description.IsDoubleSided ? CullModeFlags.None : CullModeFlags.BackBit,
            FrontFace = FrontFace.CounterClockwise,
            LineWidth = 1f
        };

        var multisample = new PipelineMultisampleStateCreateInfo
        {
            SType = StructureType.PipelineMultisampleStateCreateInfo,
            RasterizationSamples = description.SampleCount.ToVulkan()
        };

        // Depth is reversed, so closer fragments have greater values. Transparent fragments must not hide others that
        // are drawn later.
        var depthStencil = new PipelineDepthStencilStateCreateInfo
        {
            SType = StructureType.PipelineDepthStencilStateCreateInfo,
            DepthTestEnable = description.UsesDepth,
            DepthWriteEnable = description.UsesDepth && !description.UsesAlphaBlending,
            DepthCompareOp = CompareOp.GreaterOrEqual
        };

        var blendAttachment = new PipelineColorBlendAttachmentState
        {
            BlendEnable = description.UsesAlphaBlending,
            SrcColorBlendFactor = BlendFactor.SrcAlpha,
            DstColorBlendFactor = BlendFactor.OneMinusSrcAlpha,
            ColorBlendOp = BlendOp.Add,
            SrcAlphaBlendFactor = BlendFactor.One,
            DstAlphaBlendFactor = BlendFactor.OneMinusSrcAlpha,
            AlphaBlendOp = BlendOp.Add,
            ColorWriteMask = description.KeepsColor
                ? ColorComponentFlags.None
                : ColorComponentFlags.RBit | ColorComponentFlags.GBit | ColorComponentFlags.BBit |
                  ColorComponentFlags.ABit
        };

        var blend = new PipelineColorBlendStateCreateInfo
        {
            SType = StructureType.PipelineColorBlendStateCreateInfo,
            AttachmentCount = colorAttachmentCount,
            PAttachments = &blendAttachment
        };

        var dynamicStates = stackalloc DynamicState[] { DynamicState.Viewport, DynamicState.Scissor };

        var dynamic = new PipelineDynamicStateCreateInfo
        {
            SType = StructureType.PipelineDynamicStateCreateInfo,
            DynamicStateCount = 2,
            PDynamicStates = dynamicStates
        };

        var rendering = new PipelineRenderingCreateInfo
        {
            SType = StructureType.PipelineRenderingCreateInfo,
            ColorAttachmentCount = colorAttachmentCount,
            PColorAttachmentFormats = &colorFormat,
            DepthAttachmentFormat = description.UsesDepth ? VulkanDepthFormat : Format.Undefined
        };

        var createInfo = new GraphicsPipelineCreateInfo
        {
            SType = StructureType.GraphicsPipelineCreateInfo,
            PNext = &rendering,
            StageCount = fragmentShader.HasValue ? 2u : 1u,
            PStages = stages,
            PVertexInputState = &vertexInput,
            PInputAssemblyState = &inputAssembly,
            PViewportState = &viewport,
            PRasterizationState = &rasterization,
            PMultisampleState = &multisample,
            PDepthStencilState = &depthStencil,
            PColorBlendState = &blend,
            PDynamicState = &dynamic,
            Layout = layout
        };

        var result = api.CreateGraphicsPipelines(device, default, 1, in createInfo, null, out var pipeline);

        SilkMarshal.Free((nint)vertexEntryPoint);
        SilkMarshal.Free((nint)fragmentEntryPoint);
        result.ThrowIfFailed("vkCreateGraphicsPipelines");

        return pipeline;
    }
}
