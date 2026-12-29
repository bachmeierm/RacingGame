using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>
/// Knows for every place which lamps can reach it, so that thousands of them only cost time where they shine. The grid
/// is flat, because lamps rarely hang above each other.
/// </summary>
/// <param name="Origin">The first corner of the grid.</param>
/// <param name="Columns">The number of cells along X, 0 without lamps.</param>
/// <param name="Rows">The number of cells along Z.</param>
/// <param name="Cells">The first index and the number of indices for each cell, row by row.</param>
/// <param name="Indices">The lamps of all cells.</param>
internal sealed record LampGrid(Vector2 Origin, int Columns, int Rows, LampCell[] Cells, uint[] Indices)
{
    /// <summary>The edge length of a cell in meters. Must match Lamps.hlsli.</summary>
    public const float CellSize = 8f;

    // More would mean that a brightness or a range is far too high.
    private const int MaxCellCount = 1_000_000;

    public static LampGrid Create(ReadOnlySpan<SpotLight> lamps)
    {
        if (lamps.IsEmpty)
        {
            return new LampGrid(Vector2.Zero, Columns: 0, Rows: 0, [], []);
        }

        var (minimum, maximum) = (new Vector2(float.PositiveInfinity), new Vector2(float.NegativeInfinity));

        foreach (ref readonly var lamp in lamps)
        {
            minimum = Vector2.Min(minimum, GetCenter(lamp) - new Vector2(lamp.Range));
            maximum = Vector2.Max(maximum, GetCenter(lamp) + new Vector2(lamp.Range));
        }

        var size = (maximum - minimum) / CellSize;
        var (columns, rows) = ((int)size.X + 1, (int)size.Y + 1);

        if ((long)columns * rows > MaxCellCount)
        {
            throw new ArgumentException($"The lamps are spread over {columns} x {rows} cells.");
        }

        var lists = new List<uint>[columns * rows];

        for (var i = 0; i < lamps.Length; i++)
        {
            AddLamp(lists, columns, minimum, lamps[i], (uint)i);
        }

        var cells = new LampCell[lists.Length];
        var indices = new List<uint>();

        for (var i = 0; i < lists.Length; i++)
        {
            cells[i] = new LampCell((uint)indices.Count, (uint)(lists[i]?.Count ?? 0));
            indices.AddRange(lists[i] ?? []);
        }

        return new LampGrid(minimum, columns, rows, cells, [.. indices]);
    }

    private static Vector2 GetCenter(in SpotLight lamp) => new(lamp.Position.X, lamp.Position.Z);

    private static void AddLamp(List<uint>[] lists, int columns, Vector2 minimum, in SpotLight lamp, uint index)
    {
        var center = GetCenter(lamp) - minimum;
        var first = (center - new Vector2(lamp.Range)) / CellSize;
        var last = (center + new Vector2(lamp.Range)) / CellSize;

        for (var row = (int)first.Y; row <= (int)last.Y; row++)
        {
            for (var column = (int)first.X; column <= (int)last.X; column++)
            {
                if (Reaches(lamp, new Vector2(column, row) * CellSize - center))
                {
                    (lists[row * columns + column] ??= []).Add(index);
                }
            }
        }
    }

    /// <param name="lamp">The lamp.</param>
    /// <param name="corner">The first corner of a cell relative to the lamp.</param>
    /// <returns>False if the lamp certainly lights nothing above or below the cell.</returns>
    private static bool Reaches(in SpotLight lamp, Vector2 corner)
    {
        // A cell is a stack of cubes. The cone of light is compared with a sphere around each of them.
        const float cubeRadius = CellSize * 0.8661f;
        var outerSine = MathF.Sqrt(1f - lamp.OuterCosine * lamp.OuterCosine);
        var layers = (int)MathF.Ceiling(lamp.Range / CellSize);

        for (var layer = -layers; layer < layers; layer++)
        {
            var minimum = new Vector3(corner.X, layer * CellSize, corner.Y);
            var closest = Vector3.Clamp(Vector3.Zero, minimum, minimum + new Vector3(CellSize));
            var middle = minimum + new Vector3(CellSize / 2f);
            var along = Vector3.Dot(middle, lamp.Direction);
            var beside = MathF.Sqrt(MathF.Max(middle.LengthSquared() - along * along, 0f));

            if (closest.LengthSquared() < lamp.Range * lamp.Range &&
                beside * lamp.OuterCosine - along * outerSine < cubeRadius)
            {
                return true;
            }
        }

        return false;
    }
}
