using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>
/// The hill above a tunnel. The terrain has one height at every place and is cut open for the road, so the ground above
/// it is a surface of its own.
/// </summary>
/// <remarks>It has the shape of the terrain without any road, so other roads must not touch the ground above.</remarks>
/// <param name="Columns">The column of the first corner of each cell.</param>
/// <param name="Rows">The row of the first corner of each cell.</param>
public sealed record TunnelCover(int[] Columns, int[] Rows)
{
    // Smaller changes of the terrain leave no visible gap.
    private const float MinDepth = 0.02f;

    // Covers the slopes beside the road near the ends of a tunnel. The portals are as wide.
    private const float Reach = 22f;

    /// <param name="terrain">The terrain without roads.</param>
    /// <param name="fitted">The terrain with all roads cut into it.</param>
    /// <param name="roads">All roads.</param>
    /// <returns>All cells above tunnels, or null if there are none.</returns>
    public static TunnelCover? Create(HeightField terrain, HeightField fitted, IEnumerable<Road> roads)
    {
        var closest = new Dictionary<(int Column, int Row), (float Distance, bool IsTunnel)>();

        foreach (var road in roads)
        {
            if (Array.Exists(road.Samples.ToArray(), sample => sample.Structure == RoadStructure.Tunnel))
            {
                FindClosest(terrain, road, closest);
            }
        }

        var cells = closest
            .Where(pair => pair.Value.IsTunnel && IsCut(terrain, fitted, pair.Key.Column, pair.Key.Row))
            .Select(pair => pair.Key)
            .OrderBy(cell => cell.Row)
            .ThenBy(cell => cell.Column)
            .ToArray();

        return cells.Length == 0
            ? null
            : new TunnelCover([.. cells.Select(cell => cell.Column)], [.. cells.Select(cell => cell.Row)]);
    }

    /// <summary>Creates the solid surface.</summary>
    /// <param name="terrain">The terrain without roads.</param>
    public TriangleMesh CreateCollision(HeightField terrain)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();

        for (var i = 0; i < Columns.Length; i++)
        {
            var (column, row) = (Columns[i], Rows[i]);
            var first = vertices.Count;
            vertices.AddRange(
            [
                terrain.GetPoint(column, row),
                terrain.GetPoint(column, row + 1),
                terrain.GetPoint(column + 1, row + 1),
                terrain.GetPoint(column + 1, row)
            ]);

            // Divided like the cells of the terrain.
            indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
        }

        var isLoose = new bool[indices.Count / 3];
        Array.Fill(isLoose, true);

        return new TriangleMesh(terrain.Origin, [.. vertices], [.. indices], isLoose);
    }

    /// <summary>Remembers for every cell near a road whether the closest part of it is a tunnel.</summary>
    private static void FindClosest(
        HeightField terrain, Road road, Dictionary<(int Column, int Row), (float Distance, bool IsTunnel)> closest)
    {
        foreach (ref readonly var sample in road.Samples)
        {
            var center = sample.Center - terrain.Origin;
            var firstColumn = Math.Max((int)((center.X - Reach) / HeightField.Spacing), 0);
            var lastColumn = Math.Min((int)((center.X + Reach) / HeightField.Spacing), terrain.Columns - 2);
            var firstRow = Math.Max((int)((center.Z - Reach) / HeightField.Spacing), 0);
            var lastRow = Math.Min((int)((center.Z + Reach) / HeightField.Spacing), terrain.Rows - 2);

            for (var row = firstRow; row <= lastRow; row++)
            {
                for (var column = firstColumn; column <= lastColumn; column++)
                {
                    var offset = new Vector2(column + 0.5f, row + 0.5f) * HeightField.Spacing -
                                 new Vector2(center.X, center.Z);
                    var distance = offset.LengthSquared();

                    if (distance < Reach * Reach &&
                        (!closest.TryGetValue((column, row), out var other) || distance < other.Distance))
                    {
                        closest[(column, row)] = (distance, sample.Structure == RoadStructure.Tunnel);
                    }
                }
            }
        }
    }

    private static bool IsCut(HeightField terrain, HeightField fitted, int column, int row)
    {
        foreach (var (x, z) in (ReadOnlySpan<(int, int)>)[(0, 0), (1, 0), (0, 1), (1, 1)])
        {
            if (terrain.GetPoint(column + x, row + z).Y - fitted.GetPoint(column + x, row + z).Y > MinDepth)
            {
                return true;
            }
        }

        return false;
    }
}
