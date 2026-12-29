using System.Numerics;

namespace RacingGame.Cars;

/// <summary>
/// The surface at the front or the back of a car. It bulges in the middle, and its height decides how far the bumper
/// sticks out.
/// </summary>
internal sealed class CarEnd
{
    // How far the corners are behind the middle in meters.
    private const float FrontSweep = 0.13f;
    private const float BackSweep = 0.07f;

    // How far the bumpers stick out, by the distance from the top in parts of the height.
    private static readonly Curve FrontShape = new(
        (0f, -0.05f), (0.12f, -0.01f), (0.42f, 0f), (0.5f, 0.035f), (0.85f, 0.04f), (1f, 0.01f));

    private static readonly Curve BackShape = new(
        (0f, 0.01f), (0.06f, 0.025f), (0.13f, -0.02f), (0.33f, -0.02f), (0.4f, 0.03f), (0.72f, 0.035f), (1f, -0.05f));

    // Where the surface has corners, from the side to the middle.
    private static readonly float[] Columns = [1f, 0.93f, 0.84f, 0.72f, 0.56f, 0.36f, 0f];

    private readonly float halfLength;
    private readonly float direction;
    private readonly float sweep;
    private readonly Curve shape;

    private CarEnd(CarDesign design, float direction)
    {
        this.direction = direction;
        halfLength = design.BodySize.Z / 2f;
        (shape, sweep) = direction < 0f ? (FrontShape, FrontSweep) : (BackShape, BackSweep);
        Top = design.Top.Get(direction * halfLength);
        Width = design.Side.Get(direction * halfLength);
    }

    /// <summary>The height of its upper edge.</summary>
    public float Top { get; }

    /// <summary>Half of its width.</summary>
    public float Width { get; }

    public float Height => Top - CarBodyShape.Bottom;

    public static CarEnd CreateFront(CarDesign design) => new(design, -1f);

    public static CarEnd CreateBack(CarDesign design) => new(design, 1f);

    /// <returns>How far the corner at this height is ahead of the end of the body.</returns>
    private float GetCornerShift(float y) => shape.Get((Top - y) / Height) - sweep;

    /// <param name="x">The distance to the middle.</param>
    /// <param name="y">The height.</param>
    /// <param name="lift">The distance to the surface.</param>
    public Vector3 GetPoint(float x, float y, float lift = 0f) =>
        new(x, y, direction * (halfLength + GetCornerShift(y) + GetBulge(x / Width) + lift));

    /// <returns>The rotation that lets +Z look away from the surface.</returns>
    private Quaternion GetRotation(float x)
    {
        var normal = GetNormal(MathF.Abs(x), slope: 0f);

        return Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(MathF.Sign(x) * normal.X, normal.Z));
    }

    /// <summary>Closes the skin with the surface.</summary>
    /// <param name="builder">Receives it.</param>
    /// <param name="edge">The points of the last cross section from the bottom to the top.</param>
    /// <param name="getMaterial">The material above a point.</param>
    public void AddSurface(CarShapeBuilder builder, ReadOnlySpan<Vector3> edge, Func<int, CarMaterial> getMaterial)
    {
        for (var i = 0; i < edge.Length - 1; i++)
        {
            var (lower, upper) = (edge[i], edge[i + 1]);
            var rise = upper.Y - lower.Y;

            if (rise < 1e-4f)
            {
                continue;
            }

            // Smooth from side to side, with sharp lines between the heights.
            var slope = (GetShift(upper) - GetShift(lower)) / rise;

            for (var j = 0; j < Columns.Length - 1; j++)
            {
                builder.AddMirroredQuad(
                    GetInner(lower, Columns[j], slope),
                    GetInner(lower, Columns[j + 1], slope),
                    GetInner(upper, Columns[j + 1], slope),
                    GetInner(upper, Columns[j], slope),
                    getMaterial(i));
            }
        }

        // How far a point of the edge is ahead without the bulge.
        float GetShift(Vector3 corner) => direction * corner.Z - GetBulge(corner.X / Width);

        SurfacePoint GetInner(Vector3 corner, float share, float slope) => new(
            corner with
            {
                X = corner.X * share,
                Z = corner.Z + direction * (GetBulge(corner.X * share / Width) - GetBulge(corner.X / Width))
            },
            GetNormal(corner.X * share, slope));
    }

    /// <summary>Adds a panel that follows the surface on both sides of the car.</summary>
    /// <param name="builder">Receives it.</param>
    /// <param name="start">The end closer to the middle, as a distance to it. 0 for a single panel.</param>
    /// <param name="end">The other end.</param>
    /// <param name="y">The height of its middle.</param>
    /// <param name="halfHeight">Half of its height.</param>
    /// <param name="lift">How far it sticks out.</param>
    /// <param name="material">What it is made of.</param>
    public void AddPanel(
        CarShapeBuilder builder,
        float start,
        float end,
        float y,
        float halfHeight,
        float lift,
        CarMaterial material)
    {
        const int count = 8;

        for (var i = 0; i < count; i++)
        {
            var (from, to) = (float.Lerp(start, end, i / (float)count), float.Lerp(start, end, (i + 1f) / count));

            // It is flat, so the bumper behind it does not bend it.
            var (a, b) = (GetPoint(from, y, lift), GetPoint(to, y, lift));
            var up = Vector3.UnitY * halfHeight;
            var depth = new Vector3(0f, 0f, -direction * (lift + 0.05f));
            var (normalA, normalB) = (GetNormal(from, slope: 0f), GetNormal(to, slope: 0f));
            builder.AddMirroredQuad(
                new SurfacePoint(a - up, normalA), new SurfacePoint(b - up, normalB),
                new SurfacePoint(b + up, normalB), new SurfacePoint(a + up, normalA), material);
            AddMirroredQuad(builder, a + up, b + up, b + up + depth, a + up + depth, material, Vector3.UnitY);
            AddMirroredQuad(builder, a - up, b - up, b - up + depth, a - up + depth, material, -Vector3.UnitY);

            if (i == count - 1)
            {
                AddMirroredQuad(builder, b - up, b + up, b + up + depth, b - up + depth, material, Vector3.UnitX);
            }

            if (i == 0 && start > 0f)
            {
                AddMirroredQuad(builder, a - up, a + up, a + up + depth, a - up + depth, material, -Vector3.UnitX);
            }
        }
    }

    /// <summary>Adds something round that looks away from the surface on both sides of the car.</summary>
    public void AddMirroredTurned(
        CarShapeBuilder builder,
        float x,
        float y,
        ReadOnlySpan<(float Along, float Radius, CarMaterial Material)> profile)
    {
        builder.AddTurned(GetPoint(x, y), GetRotation(x), profile);
        builder.AddTurned(GetPoint(-x, y), GetRotation(-x), profile);
    }

    private float GetBulge(float share) => sweep * (1f - MathF.Pow(MathF.Min(MathF.Abs(share), 1f), 3f));

    /// <param name="x">The distance to the middle.</param>
    /// <param name="slope">How much further out the surface is one meter higher.</param>
    private Vector3 GetNormal(float x, float slope)
    {
        var bulge = -3f * sweep * x * x / (Width * Width * Width);

        return Vector3.Normalize(new Vector3(-bulge, -slope, direction));
    }

    private static void AddMirroredQuad(
        CarShapeBuilder builder, Vector3 a, Vector3 b, Vector3 c, Vector3 d, CarMaterial material, Vector3 normal) =>
        builder.AddMirroredQuad(
            new SurfacePoint(a, normal), new SurfacePoint(b, normal), new SurfacePoint(c, normal),
            new SurfacePoint(d, normal), material);
}
