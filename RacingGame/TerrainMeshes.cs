using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>Creates the visible surface of a height field.</summary>
internal static class TerrainMeshes
{
    // Small enough for 16 bit indices.
    private const int CellsPerMesh = 128;

    // The slope as the Y component of the normal, between which the ground turns into rock.
    private const float RockSlope = 0.72f;
    private const float GroundSlope = 0.9f;

    private static readonly Vector3 GroundColor = new(0.075f, 0.062f, 0.045f);
    private static readonly Vector3 RockColor = new(0.17f, 0.13f, 0.105f);

    public static IEnumerable<SceneMesh> Create(HeightField terrain)
    {
        for (var row = 0; row < terrain.Rows - 1; row += CellsPerMesh)
        {
            for (var column = 0; column < terrain.Columns - 1; column += CellsPerMesh)
            {
                yield return CreateMesh(terrain, column, row);
            }
        }
    }

    private static SceneMesh CreateMesh(HeightField terrain, int firstColumn, int firstRow)
    {
        var columns = Math.Min(CellsPerMesh, terrain.Columns - 1 - firstColumn);
        var rows = Math.Min(CellsPerMesh, terrain.Rows - 1 - firstRow);
        var origin = new Vector3(firstColumn, 0f, firstRow) * HeightField.Spacing;
        var vertices = new List<MeshVertex>((columns + 1) * (rows + 1));
        var indices = new List<ushort>(columns * rows * 6);

        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column <= columns; column++)
            {
                var normal = GetNormal(terrain, firstColumn + column, firstRow + row);
                var ground = Math.Clamp((normal.Y - RockSlope) / (GroundSlope - RockSlope), 0f, 1f);

                vertices.Add(new MeshVertex(
                    terrain.GetPoint(firstColumn + column, firstRow + row) - origin,
                    normal,
                    Vector3.Lerp(RockColor, GroundColor, ground)));
            }
        }

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var near = row * (columns + 1) + column;
                var far = near + columns + 1;

                // Must divide the cells like HeightField.
                foreach (var index in (ReadOnlySpan<int>)[near, far, far + 1, near, far + 1, near + 1])
                {
                    indices.Add((ushort)index);
                }
            }
        }

        return new SceneMesh(terrain.Origin + origin, [.. vertices], [.. indices], HasGrid: false);
    }

    private static Vector3 GetNormal(HeightField terrain, int column, int row)
    {
        var alongX = terrain.GetPoint(Math.Min(column + 1, terrain.Columns - 1), row) -
                     terrain.GetPoint(Math.Max(column - 1, 0), row);
        var alongZ = terrain.GetPoint(column, Math.Min(row + 1, terrain.Rows - 1)) -
                     terrain.GetPoint(column, Math.Max(row - 1, 0));

        return Vector3.Normalize(Vector3.Cross(alongZ, alongX));
    }
}
