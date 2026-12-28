namespace RacingGame.RHI.Vulkan;

/// <summary>
/// Stores values in a fixed number of slots. Removing happens in two steps, because the GPU may still use a value whose
/// handle is already invalid: <see cref="Retire"/> invalidates the handle, <see cref="Release"/> frees the slot.
/// </summary>
/// <remarks>Generation 0 is never used, which keeps default handles invalid.</remarks>
internal sealed class HandlePool<T>
    where T : struct
{
    private readonly T[] values;
    private readonly uint[] generations;
    private readonly uint[] freeSlots;
    private int freeCount;

    public HandlePool(int capacity)
    {
        values = new T[capacity];
        generations = new uint[capacity];
        freeSlots = new uint[capacity];
        freeCount = capacity;

        Array.Fill(generations, 1u);

        // Reversed, so that slots are handed out in ascending order.
        for (var i = 0; i < capacity; i++)
        {
            freeSlots[i] = (uint)(capacity - 1 - i);
        }
    }

    public (uint Index, uint Generation) Add(in T value)
    {
        if (freeCount == 0)
        {
            throw new InvalidOperationException($"All {values.Length} slots for {typeof(T).Name} are in use.");
        }

        var index = freeSlots[--freeCount];
        values[index] = value;

        return (index, generations[index]);
    }

    public ref readonly T Get(uint index, uint generation)
    {
        if (index >= generations.Length || generations[index] != generation)
        {
            throw new InvalidOperationException(
                $"The handle {index}:{generation} does not refer to a live {typeof(T).Name}.");
        }

        return ref values[index];
    }

    /// <summary>Invalidates the handle. The value and its slot stay reserved until <see cref="Release"/>.</summary>
    public void Retire(uint index, uint generation)
    {
        _ = Get(index, generation);
        generations[index] = generation == uint.MaxValue ? 1 : generation + 1;
    }

    /// <summary>Returns the value of a retired slot and makes the slot available again.</summary>
    public T Release(uint index)
    {
        var value = values[index];
        values[index] = default;
        freeSlots[freeCount++] = index;

        return value;
    }
}
