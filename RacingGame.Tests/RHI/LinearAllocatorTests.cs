using NUnit.Framework;
using RacingGame.RHI.Vulkan;

namespace RacingGame.Tests.RHI;

public sealed class LinearAllocatorTests
{
    [Test]
    public void OffsetsAreMultiplesOfAnyAlignment()
    {
        var allocator = new LinearAllocator(capacity: 100);

        Assert.That(allocator.TryAllocate(size: 5, alignment: 1, out _), Is.True);
        Assert.That(allocator.TryAllocate(size: 12, alignment: 12, out var offset), Is.True);
        Assert.That(offset, Is.EqualTo(12));
    }

    [Test]
    public void AllocationFailsWhenFullAndSucceedsAfterReset()
    {
        var allocator = new LinearAllocator(capacity: 64);

        Assert.That(allocator.TryAllocate(size: 60, alignment: 1, out _), Is.True);
        Assert.That(allocator.TryAllocate(size: 1, alignment: 64, out _), Is.False);
        Assert.That(allocator.TryAllocate(size: 5, alignment: 1, out _), Is.False);
        Assert.That(allocator.TryAllocate(size: 4, alignment: 1, out _), Is.True);

        allocator.Reset();

        Assert.That(allocator.TryAllocate(size: 64, alignment: 64, out var offset), Is.True);
        Assert.That(offset, Is.Zero);
    }
}
