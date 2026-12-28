using Silk.NET.Vulkan;

namespace RacingGame.RHI.Vulkan;

/// <summary>Measures the passes of one frame in flight with a pair of timestamps for each of them.</summary>
internal sealed unsafe class GpuTimer : IDisposable
{
    private const uint QueryCount = CommandList.MaxTimedPasses * 2;

    private readonly Vk api;
    private readonly Device device;
    private readonly CommandBuffer commands;
    private readonly QueryPool queries;
    private readonly float millisecondsPerTick;
    private readonly ulong validBits;

    // One bit per pass. Reading a query that was not written is an error.
    private uint begunPasses;
    private uint endedPasses;

    public GpuTimer(VulkanDevice device, uint queueFamily, CommandBuffer commands)
    {
        api = device.Api;
        this.device = device.Handle;
        this.commands = commands;

        api.GetPhysicalDeviceProperties(device.PhysicalDevice, out var properties);
        millisecondsPerTick = properties.Limits.TimestampPeriod / 1_000_000f;
        validBits = GetValidBits(device.PhysicalDevice, queueFamily);

        var createInfo = new QueryPoolCreateInfo
        {
            SType = StructureType.QueryPoolCreateInfo,
            QueryType = QueryType.Timestamp,
            QueryCount = QueryCount
        };

        api.CreateQueryPool(this.device, in createInfo, null, out queries).ThrowIfFailed("vkCreateQueryPool");
    }

    public ulong Handle => queries.Handle;

    /// <summary>Reads the last frame of this timer and prepares the next one. The GPU must have finished it.</summary>
    /// <param name="passTimes">Receives the time of every pass in milliseconds, 0 for unused ones.</param>
    public void BeginFrame(Span<float> passTimes)
    {
        var timestamps = stackalloc ulong[2];

        for (var pass = 0; pass < CommandList.MaxTimedPasses; pass++)
        {
            passTimes[pass] = 0f;

            if ((endedPasses & (1u << pass)) != 0)
            {
                api.GetQueryPoolResults(
                    device,
                    queries,
                    (uint)pass * 2,
                    2,
                    2 * sizeof(ulong),
                    timestamps,
                    sizeof(ulong),
                    QueryResultFlags.Result64Bit).ThrowIfFailed("vkGetQueryPoolResults");

                passTimes[pass] = ((timestamps[1] - timestamps[0]) & validBits) * millisecondsPerTick;
            }
        }

        begunPasses = 0;
        endedPasses = 0;
        api.CmdResetQueryPool(commands, queries, 0, QueryCount);
    }

    public void BeginPass(int pass)
    {
        var bit = GetBit(pass);

        if ((begunPasses & bit) != 0)
        {
            throw new InvalidOperationException($"Pass {pass} was already measured in this frame.");
        }

        begunPasses |= bit;
        WriteTimestamp((uint)pass * 2);
    }

    public void EndPass(int pass)
    {
        var bit = GetBit(pass);

        if ((begunPasses & ~endedPasses & bit) == 0)
        {
            throw new InvalidOperationException($"The measurement of pass {pass} has not begun.");
        }

        endedPasses |= bit;
        WriteTimestamp((uint)pass * 2 + 1);
    }

    public void Dispose()
    {
        api.DestroyQueryPool(device, queries, null);
    }

    private static uint GetBit(int pass)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(pass);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(pass, CommandList.MaxTimedPasses);

        return 1u << pass;
    }

    private ulong GetValidBits(PhysicalDevice physicalDevice, uint queueFamily)
    {
        uint count = 0;
        api.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, ref count, null);
        var families = stackalloc QueueFamilyProperties[(int)count];
        api.GetPhysicalDeviceQueueFamilyProperties(physicalDevice, ref count, families);

        return families[queueFamily].TimestampValidBits switch
        {
            0 => throw new NotSupportedException("The GPU cannot measure times on its graphics queue."),
            >= 64 => ulong.MaxValue,
            var bits => (1ul << (int)bits) - 1
        };
    }

    // Both timestamps wait for all earlier commands, so a pass is not blamed for the work in front of it.
    private void WriteTimestamp(uint query) =>
        api.CmdWriteTimestamp2(commands, PipelineStageFlags2.AllCommandsBit, queries, query);
}
