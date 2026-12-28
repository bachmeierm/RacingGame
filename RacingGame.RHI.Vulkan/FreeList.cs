namespace RacingGame.RHI.Vulkan;

/// <summary>
/// Manages the free ranges of a memory block. Allocates first fit and merges neighbors when a range is freed.
/// </summary>
internal sealed class FreeList
{
    private readonly Range[] ranges;
    private int count = 1;

    /// <param name="size">The size of the managed memory.</param>
    /// <param name="capacity">The highest number of separate free ranges.</param>
    public FreeList(ulong size, int capacity)
    {
        ranges = new Range[capacity];
        ranges[0] = new Range(Start: 0, End: size);
    }

    public bool TryAllocate(ulong size, ulong alignment, out ulong offset)
    {
        for (var i = 0; i < count; i++)
        {
            var range = ranges[i];
            offset = Alignment.AlignUp(range.Start, alignment);

            if (offset > range.End || size > range.End - offset)
            {
                continue;
            }

            var before = new Range(range.Start, offset);
            var after = new Range(offset + size, range.End);

            if (before.IsEmpty && after.IsEmpty)
            {
                RemoveAt(i);
            }
            else if (before.IsEmpty)
            {
                ranges[i] = after;
            }
            else
            {
                ranges[i] = before;

                if (!after.IsEmpty)
                {
                    InsertAt(i + 1, after);
                }
            }

            return true;
        }

        offset = 0;
        return false;
    }

    public void Free(ulong offset, ulong size)
    {
        var freed = new Range(offset, offset + size);

        // The ranges are sorted, so this is the first one behind the freed range.
        var next = 0;

        while (next < count && ranges[next].Start < freed.Start)
        {
            next++;
        }

        var hasPrevious = next > 0;
        var hasNext = next < count;

        if ((hasPrevious && ranges[next - 1].End > freed.Start) || (hasNext && ranges[next].Start < freed.End))
        {
            throw new InvalidOperationException($"The range {freed.Start}-{freed.End} is already free.");
        }

        var touchesPrevious = hasPrevious && ranges[next - 1].End == freed.Start;
        var touchesNext = hasNext && ranges[next].Start == freed.End;

        if (touchesPrevious && touchesNext)
        {
            ranges[next - 1] = new Range(ranges[next - 1].Start, ranges[next].End);
            RemoveAt(next);
        }
        else if (touchesPrevious)
        {
            ranges[next - 1] = new Range(ranges[next - 1].Start, freed.End);
        }
        else if (touchesNext)
        {
            ranges[next] = new Range(freed.Start, ranges[next].End);
        }
        else
        {
            InsertAt(next, freed);
        }
    }

    private void InsertAt(int index, Range range)
    {
        if (count == ranges.Length)
        {
            throw new InvalidOperationException($"The memory block is split into more than {ranges.Length} free ranges.");
        }

        Array.Copy(ranges, index, ranges, index + 1, count - index);
        ranges[index] = range;
        count++;
    }

    private void RemoveAt(int index)
    {
        count--;
        Array.Copy(ranges, index + 1, ranges, index, count - index);
    }

    private readonly record struct Range(ulong Start, ulong End)
    {
        public bool IsEmpty => Start == End;
    }
}
