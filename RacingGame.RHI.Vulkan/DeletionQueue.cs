namespace RacingGame.RHI.Vulkan;

/// <summary>Holds items back until the GPU has finished the last frame that may use them.</summary>
internal sealed class DeletionQueue<T>(int capacity)
    where T : struct
{
    private readonly (T Item, ulong LastFrame)[] entries = new (T, ulong)[capacity];
    private int first;
    private int count;

    /// <param name="item">The item to hold back.</param>
    /// <param name="lastFrame">The last frame that may use the item. Must not decrease between calls.</param>
    public void Enqueue(T item, ulong lastFrame)
    {
        if (count == entries.Length)
        {
            throw new InvalidOperationException($"More than {entries.Length} deletions are pending.");
        }

        entries[(first + count) % entries.Length] = (item, lastFrame);
        count++;
    }

    public bool TryDequeue(ulong finishedFrame, out T item)
    {
        if (count == 0 || entries[first].LastFrame > finishedFrame)
        {
            item = default;
            return false;
        }

        item = entries[first].Item;
        first = (first + 1) % entries.Length;
        count--;

        return true;
    }
}
