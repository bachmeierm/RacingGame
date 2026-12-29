using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Streets;

/// <summary>Covers the terrain between the streets of a city.</summary>
internal static class BlockGround
{
    /// <returns>One value for each cell of the terrain, row by row like its heights.</returns>
    public static GroundKind[] Create(HeightField terrain, StreetNetwork network)
    {
        var result = new GroundKind[terrain.Columns * terrain.Rows];

        foreach (var block in network.Blocks)
        {
            if (block.Style is { } style)
            {
                Cover(result, terrain, network.Origin, block, GetGround(style));
            }
        }

        return result;
    }

    private static GroundKind GetGround(BlockStyle style) =>
        style is BlockStyle.Villas or BlockStyle.University ? GroundKind.Lawn : GroundKind.Paved;

    private static void Cover(
        GroundKind[] cells,
        HeightField terrain,
        WorldPosition origin,
        StreetBlock block,
        GroundKind kind)
    {
        var offset = origin - terrain.Origin;
        var firstRow = Math.Max((int)((block.Outline.Min(point => point.Z) + offset.Z) / HeightField.Spacing), 0);
        var lastRow = Math.Min(
            (int)((block.Outline.Max(point => point.Z) + offset.Z) / HeightField.Spacing), terrain.Rows - 1);
        var firstColumn = Math.Max((int)((block.Outline.Min(point => point.X) + offset.X) / HeightField.Spacing), 0);
        var lastColumn = Math.Min(
            (int)((block.Outline.Max(point => point.X) + offset.X) / HeightField.Spacing), terrain.Columns - 1);

        for (var row = firstRow; row <= lastRow; row++)
        {
            for (var column = firstColumn; column <= lastColumn; column++)
            {
                // The center of the cell decides. The sidewalks hide the uneven edge.
                var x = (column + 0.5f) * HeightField.Spacing - offset.X;
                var z = (row + 0.5f) * HeightField.Spacing - offset.Z;

                if (block.Contains(x, z))
                {
                    cells[row * terrain.Columns + column] = kind;
                }
            }
        }
    }
}
