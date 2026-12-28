using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Editor;

internal enum TerrainTool
{
    Raise,
    Lower,
    Smooth
}

/// <summary>Changes the terrain in a circle with a soft edge.</summary>
internal static class TerrainBrush
{
    /// <param name="terrain">The terrain, which stays as it is.</param>
    /// <param name="tool">What to do.</param>
    /// <param name="center">The middle of the circle, its height does not matter.</param>
    /// <param name="radius">The radius in meters.</param>
    /// <param name="amount">The change in the middle in meters. For smoothing, 1 removes most of a bump.</param>
    /// <returns>The changed terrain.</returns>
    public static HeightField Apply(
        HeightField terrain,
        TerrainTool tool,
        WorldPosition center,
        float radius,
        float amount)
    {
        var heights = terrain.Heights.ToArray();
        var offset = center - terrain.Origin;
        var (firstColumn, lastColumn) = GetRange(offset.X, radius, terrain.Columns);
        var (firstRow, lastRow) = GetRange(offset.Z, radius, terrain.Rows);

        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                var alongX = column * HeightField.Spacing - offset.X;
                var alongZ = row * HeightField.Spacing - offset.Z;
                var progress = 1f - MathF.Sqrt(alongX * alongX + alongZ * alongZ) / radius;

                if (progress <= 0f)
                {
                    continue;
                }

                var strength = progress * progress * (3f - 2f * progress);
                ref var height = ref heights[row * terrain.Columns + column];

                height = tool switch
                {
                    TerrainTool.Raise => height + amount * strength,
                    TerrainTool.Lower => height - amount * strength,
                    _ => float.Lerp(height, GetAverage(terrain, column, row), (1f - MathF.Exp(-amount)) * strength)
                };
            }
        }

        return new HeightField(terrain.Origin.X, terrain.Origin.Z, terrain.Columns, terrain.Rows, heights);
    }

    /// <returns>False outside of the terrain.</returns>
    public static bool TryGetHeight(HeightField terrain, double x, double z, out float height)
    {
        var column = (x - terrain.Origin.X) / HeightField.Spacing;
        var row = (z - terrain.Origin.Z) / HeightField.Spacing;

        if (!(column >= 0 && row >= 0 && column < terrain.Columns - 1 && row < terrain.Rows - 1))
        {
            height = 0f;
            return false;
        }

        var (firstColumn, firstRow) = ((int)column, (int)row);
        var (alongX, alongZ) = ((float)(column - firstColumn), (float)(row - firstRow));
        var a = terrain.GetPoint(firstColumn, firstRow).Y;
        var b = terrain.GetPoint(firstColumn + 1, firstRow).Y;
        var c = terrain.GetPoint(firstColumn, firstRow + 1).Y;
        var d = terrain.GetPoint(firstColumn + 1, firstRow + 1).Y;

        // The two triangles of a cell, divided like in HeightField.
        height = alongZ > alongX
            ? a + (c - a) * alongZ + (d - c) * alongX
            : a + (b - a) * alongX + (d - b) * alongZ;

        return true;
    }

    private static (int First, int Last) GetRange(float center, float radius, int count) => (
        (int)Math.Clamp(MathF.Ceiling((center - radius) / HeightField.Spacing), 0f, count),
        (int)Math.Clamp(MathF.Floor((center + radius) / HeightField.Spacing), -1f, count - 1));

    /// <returns>The average of a grid point and its neighbors.</returns>
    private static float GetAverage(HeightField terrain, int column, int row)
    {
        var sum = 0f;
        var count = 0;

        for (var i = Math.Max(row - 1, 0); i <= Math.Min(row + 1, terrain.Rows - 1); i++)
        {
            for (var j = Math.Max(column - 1, 0); j <= Math.Min(column + 1, terrain.Columns - 1); j++)
            {
                sum += terrain.GetPoint(j, i).Y;
                count++;
            }
        }

        return sum / count;
    }
}
