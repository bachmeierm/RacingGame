using System.Numerics;

namespace RacingGame.Simulation.Nature;

/// <summary>A sphere of 80 triangles of almost the same size, the start of all irregular round shapes.</summary>
public static class Icosphere
{
    private static readonly (Vector3[] Corners, int[] Indices) Sphere = Create();

    /// <summary>The corners, all with the distance 1 from the center.</summary>
    public static ReadOnlySpan<Vector3> Corners => Sphere.Corners;

    /// <summary>Three corners for each triangle, counterclockwise when seen from outside.</summary>
    public static ReadOnlySpan<int> Indices => Sphere.Indices;

    /// <summary>Divides every side of an icosahedron into four triangles.</summary>
    private static (Vector3[] Corners, int[] Indices) Create()
    {
        var golden = (1f + MathF.Sqrt(5f)) / 2f;
        var corners = new List<Vector3>
        {
            new(-1f, golden, 0f), new(1f, golden, 0f), new(-1f, -golden, 0f), new(1f, -golden, 0f),
            new(0f, -1f, golden), new(0f, 1f, golden), new(0f, -1f, -golden), new(0f, 1f, -golden),
            new(golden, 0f, -1f), new(golden, 0f, 1f), new(-golden, 0f, -1f), new(-golden, 0f, 1f)
        };
        ReadOnlySpan<int> sides =
        [
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        ];
        var middles = new Dictionary<(int, int), int>();
        var indices = new List<int>();

        for (var i = 0; i < sides.Length; i += 3)
        {
            var (a, b, c) = (sides[i], sides[i + 1], sides[i + 2]);
            var (ab, bc, ca) = (GetMiddle(a, b), GetMiddle(b, c), GetMiddle(c, a));
            indices.AddRange([a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca]);
        }

        return ([.. corners.Select(Vector3.Normalize)], [.. indices]);

        int GetMiddle(int first, int second)
        {
            var key = (Math.Min(first, second), Math.Max(first, second));

            if (!middles.TryGetValue(key, out var middle))
            {
                middle = corners.Count;
                corners.Add(corners[first] + corners[second]);
                middles.Add(key, middle);
            }

            return middle;
        }
    }
}
