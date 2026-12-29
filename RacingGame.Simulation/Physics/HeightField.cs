using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// An immovable landscape with one height per grid point, solid from above. The triangles are created
/// when they are needed, because storing them would take about 30 times the memory of the heights.
/// </summary>
public sealed class HeightField
{
    /// <summary>The distance between two grid points in meters.</summary>
    public const float Spacing = 2f;

    private readonly float[] heights;
    private readonly GroundKind[] ground;

    /// <param name="originX">The position of the first column.</param>
    /// <param name="originZ">The position of the first row.</param>
    /// <param name="columns">The number of grid points along X.</param>
    /// <param name="rows">The number of grid points along Z.</param>
    /// <param name="heights">The heights in meters, row by row. The height field takes ownership.</param>
    /// <param name="ground">
    /// What covers the cells, with one value per grid point for the cell behind it. Null for wild ground everywhere.
    /// </param>
    public HeightField(
        double originX,
        double originZ,
        int columns,
        int rows,
        float[] heights,
        GroundKind[]? ground = null)
    {
        if (columns < 2 || rows < 2 || heights.Length != (long)columns * rows)
        {
            throw new ArgumentException($"{columns} x {rows} grid points do not match {heights.Length} heights.");
        }

        if (!double.IsFinite(originX) || !double.IsFinite(originZ) || heights.Any(height => !float.IsFinite(height)))
        {
            throw new ArgumentException("The heights and the origin must be finite.");
        }

        if (ground != null && ground.Length != heights.Length)
        {
            throw new ArgumentException($"{ground.Length} kinds of ground do not match {heights.Length} heights.");
        }

        Origin = new WorldPosition(originX, 0, originZ);
        Columns = columns;
        Rows = rows;
        this.heights = heights;
        this.ground = ground ?? new GroundKind[heights.Length];
    }

    /// <summary>The position of the first grid point at height 0.</summary>
    public WorldPosition Origin { get; }

    public int Columns { get; }

    public int Rows { get; }

    /// <summary>All heights, row by row.</summary>
    public ReadOnlySpan<float> Heights => heights;

    /// <summary>What covers the cells, in the order of the heights.</summary>
    public ReadOnlySpan<GroundKind> Ground => ground;

    /// <returns>The grid point relative to <see cref="Origin"/>.</returns>
    public Vector3 GetPoint(int column, int row) =>
        new(column * Spacing, heights[row * Columns + column], row * Spacing);

    /// <returns>False outside of the field.</returns>
    public bool TryGetHeight(double x, double z, out float height)
    {
        var column = (x - Origin.X) / Spacing;
        var row = (z - Origin.Z) / Spacing;

        if (!(column >= 0 && row >= 0 && column < Columns - 1 && row < Rows - 1))
        {
            height = 0f;
            return false;
        }

        var (firstColumn, firstRow) = ((int)column, (int)row);
        var (alongX, alongZ) = ((float)(column - firstColumn), (float)(row - firstRow));
        var a = GetPoint(firstColumn, firstRow).Y;
        var b = GetPoint(firstColumn + 1, firstRow).Y;
        var c = GetPoint(firstColumn, firstRow + 1).Y;
        var d = GetPoint(firstColumn + 1, firstRow + 1).Y;

        // The two triangles of a cell, divided like in the query.
        height = alongZ > alongX
            ? a + (c - a) * alongZ + (d - c) * alongX
            : a + (b - a) * alongX + (d - b) * alongZ;

        return true;
    }

    /// <summary>Starts to visit all triangles whose bounds touch a box around a point.</summary>
    /// <param name="center">The center of the box.</param>
    /// <param name="halfSize">Half of the edge lengths of the box.</param>
    internal Query FindNear(WorldPosition center, Vector3 halfSize) => new(this, center, halfSize);

    /// <summary>
    /// Every cell consists of two triangles, divided from its first corner to the opposite one. Rendering must divide
    /// the cells in the same way.
    /// </summary>
    internal ref struct Query : ITriangleQuery
    {
        private readonly HeightField field;
        private readonly Vector3 offset;
        private readonly Vector3 from;
        private readonly Vector3 to;
        private readonly int firstColumn;
        private readonly int lastColumn;
        private readonly int lastRow;

        private int column;
        private int row;
        private bool isSecondTriangle;

        public Query(HeightField field, WorldPosition center, Vector3 halfSize)
        {
            this.field = field;
            offset = field.Origin - center;
            from = -offset - halfSize;
            to = -offset + halfSize;

            // Clamped before the conversion, because a distant body may exceed the range of integers.
            firstColumn = (int)Math.Clamp(MathF.Floor(from.X / Spacing), 0f, field.Columns);
            lastColumn = (int)Math.Clamp(MathF.Floor(to.X / Spacing), -1f, field.Columns - 2);
            row = (int)Math.Clamp(MathF.Floor(from.Z / Spacing), 0f, field.Rows);
            lastRow = (int)Math.Clamp(MathF.Floor(to.Z / Spacing), -1f, field.Rows - 2);
            column = firstColumn;
        }

        public bool TryGetNext(out Triangle triangle)
        {
            while (row <= lastRow && firstColumn <= lastColumn)
            {
                var isFirst = !isSecondTriangle;

                if (isFirst && !TouchesCell())
                {
                    MoveToNextCell();
                    continue;
                }

                triangle = isFirst ? CreateFirst() : CreateSecond();

                if (isFirst)
                {
                    isSecondTriangle = true;
                }
                else
                {
                    MoveToNextCell();
                }

                return true;
            }

            triangle = default;
            return false;
        }

        private void MoveToNextCell()
        {
            isSecondTriangle = false;

            if (++column > lastColumn)
            {
                column = firstColumn;
                row++;
            }
        }

        private readonly bool TouchesCell()
        {
            var heights = field.heights;
            var near = row * field.Columns + column;
            var far = near + field.Columns;
            var (a, b, c, d) = (heights[near], heights[near + 1], heights[far], heights[far + 1]);
            var minimum = MathF.Min(MathF.Min(a, b), MathF.Min(c, d));
            var maximum = MathF.Max(MathF.Max(a, b), MathF.Max(c, d));

            return minimum <= to.Y && maximum >= from.Y;
        }

        private readonly Triangle CreateFirst() => Create(
            GetPoint(0, 0), GetPoint(0, 1), GetPoint(1, 1), (-1, 0), (1, 2), (1, 0));

        private readonly Triangle CreateSecond() => Create(
            GetPoint(0, 0), GetPoint(1, 1), GetPoint(1, 0), (0, 1), (2, 1), (0, -1));

        /// <param name="a">The first corner.</param>
        /// <param name="b">The second corner.</param>
        /// <param name="c">The third corner.</param>
        /// <param name="behindAb">The opposite corner of the neighbor at AB, relative to the cell.</param>
        /// <param name="behindBc">The opposite corner of the neighbor at BC.</param>
        /// <param name="behindCa">The opposite corner of the neighbor at CA.</param>
        private readonly Triangle Create(
            Vector3 a,
            Vector3 b,
            Vector3 c,
            (int Column, int Row) behindAb,
            (int Column, int Row) behindBc,
            (int Column, int Row) behindCa)
        {
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));

            return new Triangle(
                a + offset,
                b + offset,
                c + offset,
                normal,
                new Vector3(
                    GetMaxLean(a, b, normal, behindAb),
                    GetMaxLean(b, c, normal, behindBc),
                    GetMaxLean(c, a, normal, behindCa)),
                field.ground[row * field.Columns + column] != GroundKind.Paved);
        }

        private readonly float GetMaxLean(Vector3 start, Vector3 end, Vector3 normal, (int Column, int Row) behind)
        {
            var neighborColumn = column + behind.Column;
            var neighborRow = row + behind.Row;

            if (neighborColumn < 0 || neighborColumn >= field.Columns || neighborRow < 0 || neighborRow >= field.Rows)
            {
                return Triangle.OpenEdgeLean;
            }

            var opposite = field.GetPoint(neighborColumn, neighborRow);
            var neighborNormal = Vector3.Normalize(Vector3.Cross(start - end, opposite - end));

            return Triangle.GetMaxLean(start, normal, neighborNormal, opposite);
        }

        private readonly Vector3 GetPoint(int columnOffset, int rowOffset) =>
            field.GetPoint(column + columnOffset, row + rowOffset);
    }
}
