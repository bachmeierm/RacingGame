using NUnit.Framework;
using RacingGame.RHI.Vulkan;

namespace RacingGame.Tests.RHI;

public sealed class FreeListTests
{
    [Test]
    public void RandomAllocationsNeverOverlapAndMergeWhenFreed()
    {
        const ulong size = 4096;
        var random = new Random(Seed: 1);
        var freeList = new FreeList(size, capacity: 256);
        var live = new List<(ulong Offset, ulong Size)>();
        var rejected = 0;

        for (var i = 0; i < 5000; i++)
        {
            if (random.Next(5) < 3)
            {
                var length = (ulong)random.Next(1, 300);
                var alignment = 1ul << random.Next(0, 9);

                if (!freeList.TryAllocate(length, alignment, out var offset))
                {
                    rejected++;
                    continue;
                }

                Assert.That(offset % alignment, Is.Zero);
                Assert.That(offset + length, Is.LessThanOrEqualTo(size));
                Assert.That(live.Any(other => offset < other.Offset + other.Size && other.Offset < offset + length), Is.False);
                live.Add((offset, length));
            }
            else if (live.Count > 0)
            {
                var position = random.Next(live.Count);
                freeList.Free(live[position].Offset, live[position].Size);
                live.RemoveAt(position);
            }
        }

        foreach (var (offset, length) in live)
        {
            freeList.Free(offset, length);
        }

        Assert.That(rejected, Is.Positive, "The test must also cover a full block.");
        Assert.That(freeList.TryAllocate(size, alignment: 1, out _), Is.True, "Everything must merge into one range.");
    }

    [TestCase(32ul)]
    [TestCase(64ul)]
    [TestCase(128ul)]
    public void FreeingAFreeRangeFails(ulong offset)
    {
        var freeList = new FreeList(size: 256, capacity: 8);
        freeList.TryAllocate(size: 64, alignment: 1, out _);

        Assert.That(() => freeList.Free(offset, size: 64), Throws.InvalidOperationException);
    }
}
