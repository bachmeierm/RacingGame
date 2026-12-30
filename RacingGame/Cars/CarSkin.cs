using System.Numerics;

namespace RacingGame.Cars;

/// <summary>
/// A smooth surface over cross sections along the car. Each section is a line of points on the right side, and the left
/// side mirrors it.
/// </summary>
internal sealed class CarSkin(int sectionCount, int pointCount)
{
    private const float MinDistance = 1e-4f;

    private readonly Vector3[,] points = new Vector3[sectionCount, pointCount];

    public Vector3 this[int section, int step]
    {
        get => points[section, step];
        set => points[section, step] = value;
    }

    /// <summary>
    /// Continues a cross section from the last point of its side over a rounded edge to the middle of the car.
    /// </summary>
    /// <param name="section">The cross section.</param>
    /// <param name="last">The last point of the side.</param>
    /// <param name="edge">The height of the outer end of the top.</param>
    /// <param name="top">The height of its middle.</param>
    /// <param name="radius">The width of the rounded edge.</param>
    /// <param name="edgeSteps">The number of points on the edge.</param>
    /// <param name="topShares">Where the points of the top are, from 1 at the edge to 0 in the middle.</param>
    public void WriteTop(
        int section, int last, float edge, float top, float radius, int edgeSteps, ReadOnlySpan<float> topShares)
    {
        var start = points[section, last];
        var inner = start.X - radius;

        for (var i = 1; i <= edgeSteps; i++)
        {
            var (sine, cosine) = MathF.SinCos(MathF.PI / 2f * i / edgeSteps);
            points[section, last + i] = new Vector3(
                inner + radius * cosine, start.Y + (edge - start.Y) * sine, start.Z);
        }

        for (var i = 0; i < topShares.Length; i++)
        {
            var share = topShares[i];
            points[section, last + edgeSteps + 1 + i] = new Vector3(
                inner * share, top - (top - edge) * share * share, start.Z);
        }
    }

    /// <summary>Adds the sides between all neighboring points, on the left and the right.</summary>
    /// <param name="builder">Receives them.</param>
    /// <param name="getMaterial">The material between a section and a step and their next ones.</param>
    /// <param name="lining">
    /// What the inner side is made of, or null if nobody can see it. Glass has no inner side.
    /// </param>
    /// <param name="isIncluded">
    /// Whether the side between a section and a step and their next ones belongs to the shape, or null for all of them.
    /// </param>
    public void AddTo(
        CarShapeBuilder builder,
        Func<int, int, CarMaterial> getMaterial,
        CarMaterial? lining = null,
        Func<int, int, bool>? isIncluded = null)
    {
        for (var section = 0; section < sectionCount - 1; section++)
        {
            for (var step = 0; step < pointCount - 1; step++)
            {
                if (isIncluded?.Invoke(section, step) == false)
                {
                    continue;
                }

                var material = getMaterial(section, step);
                var (a, b) = (GetPoint(section, step), GetPoint(section, step + 1));
                var (c, d) = (GetPoint(section + 1, step + 1), GetPoint(section + 1, step));
                builder.AddMirroredQuad(a, b, c, d, material);

                if (lining is { } inner && !material.IsGlass)
                {
                    builder.AddMirroredQuad(GetInner(a), GetInner(b), GetInner(c), GetInner(d), inner);
                }
            }
        }
    }

    /// <returns>The points of a section without the first one.</returns>
    public Vector3[] GetOuterPoints(int section) =>
        [.. Enumerable.Range(1, pointCount - 1).Select(step => points[section, step])];

    private static SurfacePoint GetInner(in SurfacePoint point) =>
        new(point.Position - point.Normal * 0.012f, -point.Normal);

    /// <returns>A point with the direction that is perpendicular to the lines through its neighbors.</returns>
    private SurfacePoint GetPoint(int section, int step)
    {
        // The bottom has its own direction, everything else is smooth.
        if (step == 0)
        {
            return new SurfacePoint(points[section, step], -Vector3.UnitY);
        }

        // Above a wheel, several points lie at the edge of its arch.
        var (lower, upper) = (step - 1, step + 1);

        while (lower > 1 && Vector3.Distance(points[section, lower], points[section, step]) < MinDistance)
        {
            lower--;
        }

        while (upper < pointCount - 1 && Vector3.Distance(points[section, upper], points[section, step]) < MinDistance)
        {
            upper++;
        }

        var along = points[Math.Min(section + 1, sectionCount - 1), step] - points[Math.Max(section - 1, 0), step];
        var across = step == pointCount - 1
            ? new Vector3(-1f, 0f, 0f)
            : points[section, upper] - points[section, Math.Max(lower, 1)];
        var normal = Vector3.Cross(across, along);

        return new SurfacePoint(
            points[section, step], normal.LengthSquared() < 1e-12f ? Vector3.UnitX : Vector3.Normalize(normal));
    }
}
