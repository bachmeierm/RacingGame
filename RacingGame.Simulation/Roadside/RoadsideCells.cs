namespace RacingGame.Simulation.Roadside;

/// <summary>Finds the objects close to a place, so that a city full of them costs as little as a few.</summary>
internal sealed class RoadsideCells
{
    // Larger than a car and the largest object together, so that only a few cells matter.
    private const float CellSize = 16f;

    private readonly WorldPosition corner;
    private readonly int columns;
    private readonly int rows;

    // The objects of a cell are those from its own start to the start of the next cell.
    private readonly int[] starts;
    private readonly int[] items;

    /// <param name="objects">All objects.</param>
    /// <param name="indices">Those that can be found. They must not move.</param>
    public RoadsideCells(ReadOnlySpan<StandingObject> objects, ReadOnlySpan<int> indices)
    {
        var (minimumX, minimumZ) = (double.PositiveInfinity, double.PositiveInfinity);
        var (maximumX, maximumZ) = (double.NegativeInfinity, double.NegativeInfinity);

        foreach (var index in indices)
        {
            var position = objects[index].Pose.Position;
            (minimumX, maximumX) = (Math.Min(minimumX, position.X), Math.Max(maximumX, position.X));
            (minimumZ, maximumZ) = (Math.Min(minimumZ, position.Z), Math.Max(maximumZ, position.Z));
        }

        if (!indices.IsEmpty)
        {
            corner = new WorldPosition(minimumX, 0, minimumZ);
            columns = (int)((maximumX - minimumX) / CellSize) + 1;
            rows = (int)((maximumZ - minimumZ) / CellSize) + 1;
        }

        starts = new int[columns * rows + 1];
        items = new int[indices.Length];

        foreach (var index in indices)
        {
            starts[GetCell(objects[index]) + 1]++;
        }

        for (var i = 1; i < starts.Length; i++)
        {
            starts[i] += starts[i - 1];
        }

        var next = starts.ToArray();

        foreach (var index in indices)
        {
            items[next[GetCell(objects[index])]++] = index;
        }
    }

    /// <param name="position">The middle of the area.</param>
    /// <param name="reach">How far away the centers of the objects may be in meters.</param>
    /// <returns>The rows and columns of all cells in this area.</returns>
    public CellRange GetRange(WorldPosition position, float reach)
    {
        var offset = position - corner;

        return new CellRange(
            Math.Max((int)MathF.Floor((offset.X - reach) / CellSize), 0),
            Math.Min((int)MathF.Floor((offset.X + reach) / CellSize), columns - 1),
            Math.Max((int)MathF.Floor((offset.Z - reach) / CellSize), 0),
            Math.Min((int)MathF.Floor((offset.Z + reach) / CellSize), rows - 1));
    }

    /// <returns>The indices of the objects in neighboring cells of a row.</returns>
    public ReadOnlySpan<int> GetObjects(int row, in CellRange range) => range.FirstColumn > range.LastColumn
        ? []
        : items.AsSpan(starts[row * columns + range.FirstColumn]..starts[row * columns + range.LastColumn + 1]);

    private int GetCell(in StandingObject item)
    {
        var offset = item.Pose.Position - corner;

        return (int)(offset.Z / CellSize) * columns + (int)(offset.X / CellSize);
    }

    /// <summary>Neighboring cells. Empty if a last one is less than the first one.</summary>
    public readonly record struct CellRange(int FirstColumn, int LastColumn, int FirstRow, int LastRow);
}
