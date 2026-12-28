namespace RacingGame.RHI.Vulkan;

/// <summary>
/// Stores values in a fixed number of slots. Removing a value increases the generation of its slot, so handles that
/// still refer to it are detected. Generation 0 is never used, which keeps default handles invalid.
/// </summary>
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
        ThrowIfInvalid(index, generation);

        return ref values[index];
    }

    public T Remove(uint index, uint generation)
    {
        ThrowIfInvalid(index, generation);

        var value = values[index];
        values[index] = default;
        generations[index] = generation == uint.MaxValue ? 1 : generation + 1;
        freeSlots[freeCount++] = index;

        return value;
    }

    private void ThrowIfInvalid(uint index, uint generation)
    {
        if (index >= generations.Length || generations[index] != generation)
        {
            throw new InvalidOperationException(
                $"The handle {index}:{generation} does not refer to a live {typeof(T).Name}.");
        }
    }
}
