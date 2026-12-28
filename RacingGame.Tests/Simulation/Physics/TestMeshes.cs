using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Tests.Simulation.Physics;

internal static class TestMeshes
{
    /// <summary>Creates a grid of triangles around the origin that is solid from above.</summary>
    /// <param name="origin">The position of the mesh.</param>
    /// <param name="orientation">Rotates the whole grid around the origin.</param>
    /// <param name="size">The edge length in meters.</param>
    /// <param name="cells">The number of cells along each edge.</param>
    /// <param name="getHeight">The height at a place of the grid.</param>
    /// <param name="random">Moves the inner corners and flips the diagonals to make the mesh irregular.</param>
    public static TriangleMesh CreateGrid(
        WorldPosition origin,
        Quaternion orientation,
        float size,
        int cells,
        Func<float, float, float> getHeight,
        Random random)
    {
        var cellSize = size / cells;
        var vertices = new Vector3[(cells + 1) * (cells + 1)];

        for (var z = 0; z <= cells; z++)
        {
            for (var x = 0; x <= cells; x++)
            {
                var place = new Vector2(x, z);

                if (x > 0 && x < cells && z > 0 && z < cells)
                {
                    place += new Vector2(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * 0.6f;
                }

                place = place * cellSize - new Vector2(size / 2f);
                vertices[z * (cells + 1) + x] = Vector3.Transform(
                    new Vector3(place.X, getHeight(place.X, place.Y), place.Y), orientation);
            }
        }

        var indices = new List<int>();

        for (var z = 0; z < cells; z++)
        {
            for (var x = 0; x < cells; x++)
            {
                var a = z * (cells + 1) + x;
                var b = a + cells + 1;

                indices.AddRange(random.Next(2) == 0
                    ? [a, b, b + 1, a, b + 1, a + 1]
                    : [a, b, a + 1, a + 1, b, b + 1]);
            }
        }

        return new TriangleMesh(origin, vertices, indices.ToArray());
    }

    /// <summary>Creates the closed surface of a box from twelve triangles.</summary>
    public static TriangleMesh CreateBox(WorldPosition center, Vector3 halfSize)
    {
        var vertices = new Vector3[8];

        for (var i = 0; i < vertices.Length; i++)
        {
            vertices[i] = halfSize *
                          new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
        }

        return new TriangleMesh(
            center,
            vertices,
            [
                0, 2, 3, 0, 3, 1, 4, 5, 7, 4, 7, 6, 0, 4, 6, 0, 6, 2,
                1, 3, 7, 1, 7, 5, 0, 1, 5, 0, 5, 4, 2, 6, 7, 2, 7, 3
            ]);
    }
}
