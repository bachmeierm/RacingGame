using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>Creates the visible surface of a height field.</summary>
internal static class TerrainMeshes
{
    // Small enough for 16 bit indices.
    private const int CellsPerMesh = 128;

    // The distance between the points of the coarse triangles in cells.
    private const int CoarseStep = 2;

    // The slope as the Y component of the normal, between which the ground turns into rock.
    private const float RockSlope = 0.72f;
    private const float GroundSlope = 0.9f;

    public static readonly Vector3 RockColor = new(0.17f, 0.13f, 0.105f);

    private static readonly Vector3 GroundColor = new(0.075f, 0.062f, 0.045f);
    private static readonly Vector3 LawnColor = new(0.03f, 0.052f, 0.02f);
    private static readonly Vector3 PavedColor = new(0.085f, 0.085f, 0.088f);

    /// <returns>The number of tiles that cover the terrain.</returns>
    public static int GetTileCount(HeightField terrain) =>
        GetTilesPerRow(terrain) * CountTiles(terrain.Rows);

    public static SceneMesh CreateTile(HeightField terrain, int index)
    {
        var (column, row) = GetFirstCell(terrain, index);
        return CreateMesh(terrain, column, row);
    }

    /// <returns>True if a tile looks the same in two terrains of the same size.</returns>
    public static bool IsTileEqual(HeightField first, HeightField second, int index)
    {
        var (column, row) = GetFirstCell(first, index);

        // The normals at the border depend on one more height in every direction.
        var firstColumn = Math.Max(column - 1, 0);
        var firstRow = Math.Max(row - 1, 0);
        var lastColumn = Math.Min(column + CellsPerMesh + 1, first.Columns - 1);
        var lastRow = Math.Min(row + CellsPerMesh + 1, first.Rows - 1);

        for (var i = firstRow; i <= lastRow; i++)
        {
            var start = i * first.Columns + firstColumn;
            var length = lastColumn - firstColumn + 1;

            if (!first.Heights.Slice(start, length).SequenceEqual(second.Heights.Slice(start, length)) ||
                !first.Ground.Slice(start, length).SequenceEqual(second.Ground.Slice(start, length)))
            {
                return false;
            }
        }

        return true;
    }

    private static int GetTilesPerRow(HeightField terrain) => CountTiles(terrain.Columns);

    private static int CountTiles(int points) => (points - 1 + CellsPerMesh - 1) / CellsPerMesh;

    private static (int Column, int Row) GetFirstCell(HeightField terrain, int index)
    {
        var tilesPerRow = GetTilesPerRow(terrain);
        return (index % tilesPerRow * CellsPerMesh, index / tilesPerRow * CellsPerMesh);
    }

    private static SceneMesh CreateMesh(HeightField terrain, int firstColumn, int firstRow)
    {
        var columns = Math.Min(CellsPerMesh, terrain.Columns - 1 - firstColumn);
        var rows = Math.Min(CellsPerMesh, terrain.Rows - 1 - firstRow);
        var origin = new Vector3(firstColumn, 0f, firstRow) * HeightField.Spacing;
        var vertices = new List<MeshVertex>((columns + 1) * (rows + 1));

        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column <= columns; column++)
            {
                var normal = GetNormal(terrain, firstColumn + column, firstRow + row);
                var flatness = Math.Clamp((normal.Y - RockSlope) / (GroundSlope - RockSlope), 0f, 1f);
                var ground = terrain.Ground[(firstRow + row) * terrain.Columns + firstColumn + column];

                vertices.Add(new MeshVertex(
                    terrain.GetPoint(firstColumn + column, firstRow + row) - origin,
                    normal,
                    Vector3.Lerp(RockColor, GetColor(ground), flatness)));
            }
        }

        return new SceneMesh(
            terrain.Origin + origin, [.. vertices], CreateIndices(columns, rows, step: 1), HasGrid: false)
        {
            CoarseIndices = CreateIndices(columns, rows, CoarseStep)
        };
    }

    /// <param name="columns">The number of cells in a row.</param>
    /// <param name="rows">The number of rows of cells.</param>
    /// <param name="step">1 uses every point, 2 every second one. The border always stays complete.</param>
    private static ushort[] CreateIndices(int columns, int rows, int step)
    {
        var indices = new List<ushort>((columns / step + 1) * (rows / step + 1) * 6);

        for (var row = 0; row < rows; row += step)
        {
            for (var column = 0; column < columns; column += step)
            {
                var near = row * (columns + 1) + column;
                var far = Math.Min(row + step, rows) * (columns + 1) + column;
                var side = Math.Min(step, columns - column);

                // Must divide the cells like HeightField.
                foreach (var index in (ReadOnlySpan<int>)[near, far, far + side, near, far + side, near + side])
                {
                    indices.Add((ushort)index);
                }
            }
        }

        return [.. indices];
    }

    private static Vector3 GetColor(GroundKind ground) => ground switch
    {
        GroundKind.Lawn => LawnColor,
        GroundKind.Paved => PavedColor,
        _ => GroundColor
    };

    private static Vector3 GetNormal(HeightField terrain, int column, int row)
    {
        var alongX = terrain.GetPoint(Math.Min(column + 1, terrain.Columns - 1), row) -
                     terrain.GetPoint(Math.Max(column - 1, 0), row);
        var alongZ = terrain.GetPoint(column, Math.Min(row + 1, terrain.Rows - 1)) -
                     terrain.GetPoint(column, Math.Max(row - 1, 0));

        return Vector3.Normalize(Vector3.Cross(alongZ, alongX));
    }
}
