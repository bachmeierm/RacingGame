using NUnit.Framework;
using RacingGame.RHI.Vulkan;

namespace RacingGame.Tests.RHI;

public sealed class DeletionQueueTests
{
    [Test]
    public void ItemsAreHeldBackUntilTheirLastFrameIsFinished()
    {
        var queue = new DeletionQueue<char>(capacity: 4);
        queue.Enqueue('a', lastFrame: 1);
        queue.Enqueue('b', lastFrame: 2);

        Assert.That(queue.TryDequeue(finishedFrame: 0, out _), Is.False);
        Assert.That(queue.TryDequeue(finishedFrame: 1, out var item), Is.True);
        Assert.That(item, Is.EqualTo('a'));
        Assert.That(queue.TryDequeue(finishedFrame: 1, out _), Is.False);
        Assert.That(queue.TryDequeue(finishedFrame: 2, out item), Is.True);
        Assert.That(item, Is.EqualTo('b'));
    }

    [Test]
    public void OrderIsKeptWhenTheQueueWrapsAround()
    {
        var queue = new DeletionQueue<int>(capacity: 3);

        for (var i = 0; i < 10; i++)
        {
            queue.Enqueue(i, lastFrame: (ulong)i);
            queue.Enqueue(i + 100, lastFrame: (ulong)i);

            Assert.That(queue.TryDequeue((ulong)i, out var first), Is.True);
            Assert.That(queue.TryDequeue((ulong)i, out var second), Is.True);
            Assert.That((first, second), Is.EqualTo((i, i + 100)));
        }
    }

    [Test]
    public void ExceedingTheCapacityFails()
    {
        var queue = new DeletionQueue<int>(capacity: 1);
        queue.Enqueue(1, lastFrame: 1);

        Assert.That(() => queue.Enqueue(2, lastFrame: 1), Throws.InvalidOperationException);
    }
}
