using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// An immovable surface of triangles, solid when seen from the front. A grid finds the few triangles near a body.
/// Pieces of it can break, which removes their triangles until they are restored.
/// </summary>
/// <remarks>Queries are not thread-safe, because they mark the triangles that they have visited.</remarks>
public sealed class TriangleMesh
{
    /// <summary>Stands for a part that cannot break in place of the number of a piece.</summary>
    public const int NoPiece = Triangle.NoPiece;

    // About the size of a car, so that a query visits few cells and few distant triangles.
    private const float CellSize = 4f;

    private const float MinTriangleArea = 1e-6f;

    private readonly WorldPosition origin;
    private readonly Triangle[] triangles;

    // The triangles of cell i are cellTriangles[cellStarts[i]] to cellTriangles[cellStarts[i + 1] - 1].
    private readonly int[] cellStarts;
    private readonly int[] cellTriangles;
    private readonly Vector3 minimum;
    private readonly Vector3 maximum;
    private readonly int columns;
    private readonly int rows;

    private readonly bool[] isPieceBroken;

    // The pieces behind the three edges of each triangle, empty if nothing can break.
    private readonly int[] neighborPieces;
    private readonly uint[] lastVisits;
    private uint visit;

    /// <param name="origin">The position of the mesh.</param>
    /// <param name="vertices">The corners relative to the origin. Corners at the same place are connected.</param>
    /// <param name="indices">
    /// Three corners for each triangle, counterclockwise when seen from the solid side. At most two triangles share an
    /// edge.
    /// </param>
    /// <param name="isLoose">One value for each triangle, see <see cref="RayHit"/>. Empty for a firm mesh.</param>
    /// <param name="pieces">
    /// The number of the breakable piece for each triangle or <see cref="NoPiece"/>. Pieces that touch each other have
    /// consecutive numbers. Empty if nothing can break.
    /// </param>
    public TriangleMesh(
        WorldPosition origin,
        ReadOnlySpan<Vector3> vertices,
        ReadOnlySpan<int> indices,
        ReadOnlySpan<bool> isLoose = default,
        ReadOnlySpan<int> pieces = default)
    {
        if (indices.Length == 0 || indices.Length % 3 != 0)
        {
            throw new ArgumentException("A mesh needs three indices per triangle.");
        }

        if (!isLoose.IsEmpty && isLoose.Length != indices.Length / 3)
        {
            throw new ArgumentException("A mesh needs one ground value per triangle.");
        }

        if (!pieces.IsEmpty && pieces.Length != indices.Length / 3)
        {
            throw new ArgumentException("A mesh needs one piece per triangle.");
        }

        this.origin = origin;
        neighborPieces = new int[pieces.Length * 3];
        triangles = CreateTriangles(vertices, indices, isLoose, pieces, neighborPieces);
        lastVisits = new uint[triangles.Length];

        var lastPiece = NoPiece;

        foreach (var piece in pieces)
        {
            lastPiece = Math.Max(lastPiece, piece);
        }

        isPieceBroken = new bool[lastPiece + 1];

        minimum = new Vector3(float.PositiveInfinity);
        maximum = new Vector3(float.NegativeInfinity);

        foreach (ref readonly var triangle in triangles.AsSpan())
        {
            minimum = Vector3.Min(minimum, GetMinimum(triangle));
            maximum = Vector3.Max(maximum, GetMaximum(triangle));
        }

        columns = (int)((maximum.X - minimum.X) / CellSize) + 1;
        rows = (int)((maximum.Z - minimum.Z) / CellSize) + 1;
        (cellStarts, cellTriangles) = FillCells();
    }

    /// <summary>
    /// False for slender things. Otherwise the camera, which looks for the ground and for walls with rays, would jump
    /// at every trunk that passes between it and the car.
    /// </summary>
    public bool BlocksRays { get; init; } = true;

    /// <summary>Whether the mesh is there at all. Only for things that come and go as a whole, like a gate.</summary>
    public bool IsSolid { get; set; } = true;

    /// <summary>True if parts of the mesh can break.</summary>
    internal bool HasPieces => isPieceBroken.Length > 0;

    internal bool IsBroken(int piece) => isPieceBroken[piece];

    /// <returns>True if a piece next to this one is broken.</returns>
    internal bool HasBrokenNeighbor(int piece) =>
        (piece > 0 && isPieceBroken[piece - 1]) ||
        (piece < isPieceBroken.Length - 1 && isPieceBroken[piece + 1]);

    internal void Break(int piece)
    {
        isPieceBroken[piece] = true;
    }

    internal void RestorePieces()
    {
        Array.Clear(isPieceBroken);
    }

    /// <summary>Starts to visit all triangles whose bounds touch a box around a point.</summary>
    /// <param name="center">The center of the box.</param>
    /// <param name="halfSize">Half of the edge lengths of the box.</param>
    internal Query FindNear(WorldPosition center, Vector3 halfSize) => new(this, center, halfSize);

    private static Triangle[] CreateTriangles(
        ReadOnlySpan<Vector3> vertices,
        ReadOnlySpan<int> indices,
        ReadOnlySpan<bool> isLoose,
        ReadOnlySpan<int> pieces,
        Span<int> neighborPieces)
    {
        var corners = MergeCorners(vertices, indices);
        var normals = new Vector3[indices.Length / 3];

        // The triangle at an edge and its opposite corner, found by the direction in which it passes the edge.
        var edges = new Dictionary<(int From, int To), (int Triangle, Vector3 Opposite)>(indices.Length);

        for (var i = 0; i < normals.Length; i++)
        {
            var a = vertices[indices[i * 3]];
            var cross = Vector3.Cross(vertices[indices[i * 3 + 1]] - a, vertices[indices[i * 3 + 2]] - a);

            if (!(cross.Length() > MinTriangleArea * 2f))
            {
                throw new ArgumentException($"Triangle {i} has no area.");
            }

            normals[i] = Vector3.Normalize(cross);

            for (var edge = 0; edge < 3; edge++)
            {
                var key = (corners[i * 3 + edge], corners[i * 3 + (edge + 1) % 3]);

                if (!edges.TryAdd(key, (i, vertices[indices[i * 3 + (edge + 2) % 3]])))
                {
                    throw new ArgumentException(
                        $"Triangles {edges[key].Triangle} and {i} overlap or face in opposite directions.");
                }
            }
        }

        var result = new Triangle[normals.Length];

        for (var i = 0; i < result.Length; i++)
        {
            var a = vertices[indices[i * 3]];
            var maxLeans = Vector3.Zero;

            for (var edge = 0; edge < 3; edge++)
            {
                var key = (corners[i * 3 + (edge + 1) % 3], corners[i * 3 + edge]);

                var hasNeighbor = edges.TryGetValue(key, out var neighbor);

                maxLeans[edge] = hasNeighbor
                    ? Triangle.GetMaxLean(a, normals[i], normals[neighbor.Triangle], neighbor.Opposite)
                    : Triangle.OpenEdgeLean;

                if (!pieces.IsEmpty)
                {
                    neighborPieces[i * 3 + edge] = hasNeighbor ? pieces[neighbor.Triangle] : NoPiece;
                }
            }

            result[i] = new Triangle(
                a,
                vertices[indices[i * 3 + 1]],
                vertices[indices[i * 3 + 2]],
                normals[i],
                maxLeans,
                !isLoose.IsEmpty && isLoose[i],
                pieces.IsEmpty ? NoPiece : pieces[i]);
        }

        return result;
    }

    /// <returns>The same number for all indices whose vertices are at the same place.</returns>
    private static int[] MergeCorners(ReadOnlySpan<Vector3> vertices, ReadOnlySpan<int> indices)
    {
        var numbers = new Dictionary<Vector3, int>(vertices.Length);
        var result = new int[indices.Length];

        for (var i = 0; i < indices.Length; i++)
        {
            var vertex = vertices[indices[i]];

            if (!numbers.TryGetValue(vertex, out var number))
            {
                number = numbers.Count;
                numbers.Add(vertex, number);
            }

            result[i] = number;
        }

        return result;
    }

    /// <returns>The leaning limits of a triangle. Its edges next to broken pieces are open.</returns>
    private Vector3 GetMaxLeans(int index)
    {
        var result = triangles[index].MaxLeans;

        if (!HasPieces)
        {
            return result;
        }

        for (var edge = 0; edge < 3; edge++)
        {
            var neighbor = neighborPieces[index * 3 + edge];

            if (neighbor != NoPiece && isPieceBroken[neighbor])
            {
                result[edge] = Triangle.OpenEdgeLean;
            }
        }

        return result;
    }

    private static Vector3 GetMinimum(in Triangle triangle) =>
        Vector3.Min(triangle.A, Vector3.Min(triangle.B, triangle.C));

    private static Vector3 GetMaximum(in Triangle triangle) =>
        Vector3.Max(triangle.A, Vector3.Max(triangle.B, triangle.C));

    private (int[] Starts, int[] Triangles) FillCells()
    {
        // Counts first, so that all lists fit into one array without gaps.
        var starts = new int[columns * rows + 1];

        foreach (ref readonly var triangle in triangles.AsSpan())
        {
            foreach (var cell in GetCells(triangle))
            {
                starts[cell + 1]++;
            }
        }

        for (var i = 1; i < starts.Length; i++)
        {
            starts[i] += starts[i - 1];
        }

        var next = starts.AsSpan(0, columns * rows).ToArray();
        var result = new int[starts[^1]];

        for (var i = 0; i < triangles.Length; i++)
        {
            foreach (var cell in GetCells(triangles[i]))
            {
                result[next[cell]++] = i;
            }
        }

        return (starts, result);
    }

    private IEnumerable<int> GetCells(Triangle triangle)
    {
        var range = GetCellRange(GetMinimum(triangle), GetMaximum(triangle));

        for (var row = range.FirstRow; row <= range.LastRow; row++)
        {
            for (var column = range.FirstColumn; column <= range.LastColumn; column++)
            {
                yield return row * columns + column;
            }
        }
    }

    private CellRange GetCellRange(Vector3 from, Vector3 to) => new(
        GetCell(from.X - minimum.X, columns),
        GetCell(to.X - minimum.X, columns),
        GetCell(from.Z - minimum.Z, rows),
        GetCell(to.Z - minimum.Z, rows));

    private static int GetCell(float offset, int count) => (int)Math.Clamp(offset / CellSize, 0f, count - 1);

    private readonly record struct CellRange(int FirstColumn, int LastColumn, int FirstRow, int LastRow);

    /// <summary>Visits every triangle near a box once.</summary>
    internal ref struct Query : ITriangleQuery
    {
        private readonly TriangleMesh mesh;
        private readonly WorldPosition center;
        private readonly Vector3 from;
        private readonly Vector3 to;
        private readonly CellRange range;

        private int column;
        private int row;
        private int next;
        private int end;

        public Query(TriangleMesh mesh, WorldPosition center, Vector3 halfSize)
        {
            this.mesh = mesh;
            this.center = center;

            var localCenter = center - mesh.origin;
            from = localCenter - halfSize;
            to = localCenter + halfSize;
            range = mesh.GetCellRange(from, to);

            // One before the first cell. An empty range of rows ends the query immediately.
            column = range.FirstColumn - 1;
            row = Touches(mesh.minimum, mesh.maximum) ? range.FirstRow : range.LastRow + 1;

            if (++mesh.visit == 0)
            {
                Array.Clear(mesh.lastVisits);
                mesh.visit = 1;
            }
        }

        public bool TryGetNext(out Triangle triangle)
        {
            while (next < end || MoveToNextCell())
            {
                if (next == end)
                {
                    continue;
                }

                var index = mesh.cellTriangles[next++];

                if (mesh.lastVisits[index] == mesh.visit)
                {
                    continue;
                }

                mesh.lastVisits[index] = mesh.visit;
                ref readonly var candidate = ref mesh.triangles[index];

                if (candidate.Piece != NoPiece && mesh.IsBroken(candidate.Piece))
                {
                    continue;
                }

                if (Touches(GetMinimum(candidate), GetMaximum(candidate)))
                {
                    triangle = candidate with
                    {
                        A = GetOffset(candidate.A),
                        B = GetOffset(candidate.B),
                        C = GetOffset(candidate.C),
                        MaxLeans = mesh.GetMaxLeans(index)
                    };

                    return true;
                }
            }

            triangle = default;
            return false;
        }

        // Subtracts with double precision, so that a mesh may extend over kilometers.
        private readonly Vector3 GetOffset(Vector3 corner) => mesh.origin + corner - center;

        private readonly bool Touches(Vector3 minimum, Vector3 maximum) =>
            minimum.X <= to.X && minimum.Y <= to.Y && minimum.Z <= to.Z &&
            maximum.X >= from.X && maximum.Y >= from.Y && maximum.Z >= from.Z;

        private bool MoveToNextCell()
        {
            if (row > range.LastRow)
            {
                return false;
            }

            if (++column > range.LastColumn)
            {
                column = range.FirstColumn;

                if (++row > range.LastRow)
                {
                    return false;
                }
            }

            var cell = row * mesh.columns + column;
            next = mesh.cellStarts[cell];
            end = mesh.cellStarts[cell + 1];

            return true;
        }
    }
}
