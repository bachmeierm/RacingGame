using NUnit.Framework;
using RacingGame.RHI.Vulkan;

namespace RacingGame.Tests.RHI;

public sealed class HandlePoolTests
{
    [Test]
    public void DefaultHandleIsInvalid()
    {
        var pool = new HandlePool<int>(capacity: 1);
        pool.Add(42);

        Assert.That(() => pool.Get(index: 0, generation: 0), Throws.InvalidOperationException);
    }

    [Test]
    public void RetiringInvalidatesTheHandleButKeepsTheSlot()
    {
        var pool = new HandlePool<int>(capacity: 1);
        var handle = pool.Add(1);
        pool.Retire(handle.Index, handle.Generation);

        Assert.That(() => pool.Get(handle.Index, handle.Generation), Throws.InvalidOperationException);
        Assert.That(() => pool.Retire(handle.Index, handle.Generation), Throws.InvalidOperationException);
        Assert.That(() => pool.Add(2), Throws.InvalidOperationException);
        Assert.That(pool.Release(handle.Index), Is.EqualTo(1));
    }

    [Test]
    public void StaleHandleIsDetectedAfterItsSlotIsReused()
    {
        var pool = new HandlePool<int>(capacity: 1);
        var stale = pool.Add(1);
        pool.Retire(stale.Index, stale.Generation);
        pool.Release(stale.Index);
        var current = pool.Add(2);

        Assert.That(current.Index, Is.EqualTo(stale.Index));
        Assert.That(pool.Get(current.Index, current.Generation), Is.EqualTo(2));
        Assert.That(() => pool.Get(stale.Index, stale.Generation), Throws.InvalidOperationException);
    }

    [Test]
    public void AddingBeyondTheCapacityFails()
    {
        var pool = new HandlePool<int>(capacity: 2);
        pool.Add(1);
        pool.Add(2);

        Assert.That(() => pool.Add(3), Throws.InvalidOperationException);
    }

    [Test]
    public void LiveValuesSurviveRandomAddingAndRemoving()
    {
        const int capacity = 16;
        var random = new Random(Seed: 1);
        var pool = new HandlePool<int>(capacity);
        var live = new List<((uint Index, uint Generation) Handle, int Value)>();

        for (var i = 0; i < 1000; i++)
        {
            if (live.Count < capacity && random.Next(2) == 0)
            {
                live.Add((pool.Add(i), i));
            }
            else if (live.Count > 0)
            {
                var position = random.Next(live.Count);
                var (handle, value) = live[position];
                live.RemoveAt(position);
                pool.Retire(handle.Index, handle.Generation);
                Assert.That(pool.Release(handle.Index), Is.EqualTo(value));
            }

            foreach (var (handle, value) in live)
            {
                Assert.That(pool.Get(handle.Index, handle.Generation), Is.EqualTo(value));
            }
        }
    }
}
