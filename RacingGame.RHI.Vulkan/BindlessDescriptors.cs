using Silk.NET.Vulkan;
using Buffer = Silk.NET.Vulkan.Buffer;

namespace RacingGame.RHI.Vulkan;

/// <summary>
/// The only descriptor set and pipeline layout. Every resource occupies the array element with the index of its handle.
/// </summary>
/// <remarks>The bindings must match Bindless.hlsli.</remarks>
internal sealed unsafe class BindlessDescriptors : IDisposable
{
    public const ShaderStageFlags Stages = 
        ShaderStageFlags.VertexBit | ShaderStageFlags.FragmentBit | ShaderStageFlags.ComputeBit;

    private const uint TextureBinding = 0;
    private const uint SamplerBinding = 1;
    private const uint BufferBinding = 2;
    private const uint VolumeBinding = 3;
    private const uint BindingCount = 4;

    private readonly Vk api;
    private readonly Device device;
    private readonly DescriptorPool pool;
    private readonly DescriptorSetLayout setLayout;
    private readonly DescriptorSet set;

    public BindlessDescriptors(Vk api, Device device, uint textureCount, uint samplerCount, uint bufferCount)
    {
        this.api = api;
        this.device = device;

        setLayout = CreateSetLayout(textureCount, samplerCount, bufferCount);
        pool = CreatePool(textureCount, samplerCount, bufferCount);
        set = AllocateSet();
        PipelineLayout = CreatePipelineLayout();
    }

    public PipelineLayout PipelineLayout { get; }

    public void Bind(CommandBuffer commandBuffer)
    {
        var descriptorSet = set;

        api.CmdBindDescriptorSets(
            commandBuffer, PipelineBindPoint.Graphics, PipelineLayout, 0, 1, in descriptorSet, 0, null);
        api.CmdBindDescriptorSets(
            commandBuffer, PipelineBindPoint.Compute, PipelineLayout, 0, 1, in descriptorSet, 0, null);
    }

    public void SetTexture(uint index, ImageView view)
    {
        var imageInfo = new DescriptorImageInfo
        {
            ImageView = view,
            ImageLayout = ImageLayout.ShaderReadOnlyOptimal
        };

        Write(TextureBinding, index, DescriptorType.SampledImage, &imageInfo, null);
    }

    /// <summary>Makes a volume writable, in addition to <see cref="SetTexture"/>.</summary>
    public void SetVolume(uint index, ImageView view)
    {
        var imageInfo = new DescriptorImageInfo
        {
            ImageView = view,
            ImageLayout = ImageLayout.General
        };

        Write(VolumeBinding, index, DescriptorType.StorageImage, &imageInfo, null);
    }

    public void SetSampler(uint index, Sampler sampler)
    {
        var imageInfo = new DescriptorImageInfo { Sampler = sampler };

        Write(SamplerBinding, index, DescriptorType.Sampler, &imageInfo, null);
    }

    public void SetBuffer(uint index, Buffer buffer)
    {
        var bufferInfo = new DescriptorBufferInfo
        {
            Buffer = buffer,
            Range = Vk.WholeSize
        };

        Write(BufferBinding, index, DescriptorType.StorageBuffer, null, &bufferInfo);
    }

    public void Dispose()
    {
        api.DestroyPipelineLayout(device, PipelineLayout, null);
        api.DestroyDescriptorPool(device, pool, null);
        api.DestroyDescriptorSetLayout(device, setLayout, null);
    }

    private void Write(
        uint binding,
        uint index,
        DescriptorType type,
        DescriptorImageInfo* imageInfo,
        DescriptorBufferInfo* bufferInfo)
    {
        var write = new WriteDescriptorSet
        {
            SType = StructureType.WriteDescriptorSet,
            DstSet = set,
            DstBinding = binding,
            DstArrayElement = index,
            DescriptorCount = 1,
            DescriptorType = type,
            PImageInfo = imageInfo,
            PBufferInfo = bufferInfo
        };

        api.UpdateDescriptorSets(device, 1, in write, 0, null);
    }

    private DescriptorSetLayout CreateSetLayout(uint textureCount, uint samplerCount, uint bufferCount)
    {
        var bindings = stackalloc DescriptorSetLayoutBinding[]
        {
            new DescriptorSetLayoutBinding(TextureBinding, DescriptorType.SampledImage, textureCount, Stages),
            new DescriptorSetLayoutBinding(SamplerBinding, DescriptorType.Sampler, samplerCount, Stages),
            new DescriptorSetLayoutBinding(BufferBinding, DescriptorType.StorageBuffer, bufferCount, Stages),
            new DescriptorSetLayoutBinding(VolumeBinding, DescriptorType.StorageImage, textureCount, Stages)
        };

        // Unused elements stay empty, and new resources are added while frames are in flight.
        const DescriptorBindingFlags bindless = DescriptorBindingFlags.PartiallyBoundBit |
                                                DescriptorBindingFlags.UpdateAfterBindBit |
                                                DescriptorBindingFlags.UpdateUnusedWhilePendingBit;

        var flags = stackalloc DescriptorBindingFlags[] { bindless, bindless, bindless, bindless };

        var flagsInfo = new DescriptorSetLayoutBindingFlagsCreateInfo
        {
            SType = StructureType.DescriptorSetLayoutBindingFlagsCreateInfo,
            BindingCount = BindingCount,
            PBindingFlags = flags
        };

        var createInfo = new DescriptorSetLayoutCreateInfo
        {
            SType = StructureType.DescriptorSetLayoutCreateInfo,
            PNext = &flagsInfo,
            Flags = DescriptorSetLayoutCreateFlags.UpdateAfterBindPoolBit,
            BindingCount = BindingCount,
            PBindings = bindings
        };

        api.CreateDescriptorSetLayout(device, in createInfo, null, out var layout)
            .ThrowIfFailed("vkCreateDescriptorSetLayout");

        return layout;
    }

    private DescriptorPool CreatePool(uint textureCount, uint samplerCount, uint bufferCount)
    {
        var sizes = stackalloc DescriptorPoolSize[]
        {
            new DescriptorPoolSize(DescriptorType.SampledImage, textureCount),
            new DescriptorPoolSize(DescriptorType.Sampler, samplerCount),
            new DescriptorPoolSize(DescriptorType.StorageBuffer, bufferCount),
            new DescriptorPoolSize(DescriptorType.StorageImage, textureCount)
        };

        var createInfo = new DescriptorPoolCreateInfo
        {
            SType = StructureType.DescriptorPoolCreateInfo,
            Flags = DescriptorPoolCreateFlags.UpdateAfterBindBit,
            MaxSets = 1,
            PoolSizeCount = BindingCount,
            PPoolSizes = sizes
        };

        api.CreateDescriptorPool(device, in createInfo, null, out var descriptorPool)
            .ThrowIfFailed("vkCreateDescriptorPool");

        return descriptorPool;
    }

    private DescriptorSet AllocateSet()
    {
        var layout = setLayout;

        var allocateInfo = new DescriptorSetAllocateInfo
        {
            SType = StructureType.DescriptorSetAllocateInfo,
            DescriptorPool = pool,
            DescriptorSetCount = 1,
            PSetLayouts = &layout
        };

        api.AllocateDescriptorSets(device, in allocateInfo, out var descriptorSet)
            .ThrowIfFailed("vkAllocateDescriptorSets");

        return descriptorSet;
    }

    private PipelineLayout CreatePipelineLayout()
    {
        var layout = setLayout;
        var constants = new PushConstantRange(Stages, 0, CommandList.MaxConstantsSize);

        var createInfo = new PipelineLayoutCreateInfo
        {
            SType = StructureType.PipelineLayoutCreateInfo,
            SetLayoutCount = 1,
            PSetLayouts = &layout,
            PushConstantRangeCount = 1,
            PPushConstantRanges = &constants
        };

        api.CreatePipelineLayout(device, in createInfo, null, out var pipelineLayout)
            .ThrowIfFailed("vkCreatePipelineLayout");

        return pipelineLayout;
    }
}
