using System.Numerics;
using RacingGame.Rendering;

namespace RacingGame.Cars;

/// <summary>Collects the sides of a car.</summary>
internal sealed class CarShapeBuilder
{
    private readonly List<CarVertex> vertices = [];
    private readonly List<ushort> indices = [];
    private readonly List<ushort> glassIndices = [];

    public CarShape Build() => new([.. vertices], [.. indices, .. glassIndices], glassIndices.Count);

    /// <summary>
    /// Adds a side with four corners in the order of its outline. It faces the direction of its normals.
    /// </summary>
    public void AddQuad(
        in SurfacePoint a,
        in SurfacePoint b,
        in SurfacePoint c,
        in SurfacePoint d,
        CarMaterial material)
    {
        var first = checked((ushort)vertices.Count);
        AddVertex(a, material);
        AddVertex(b, material);
        AddVertex(c, material);
        AddVertex(d, material);

        // The diagonals span the side even if two corners are the same.
        var front = Vector3.Cross(c.Position - a.Position, d.Position - b.Position);
        var isTurned = Vector3.Dot(front, a.Normal + b.Normal + c.Normal + d.Normal) < 0f;
        ReadOnlySpan<int> order = isTurned ? [0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3];

        var target = material.IsGlass ? glassIndices : indices;

        foreach (var corner in order)
        {
            target.Add((ushort)(first + corner));
        }
    }

    /// <summary>Adds the same side on the left and the right of the car.</summary>
    public void AddMirroredQuad(
        in SurfacePoint a,
        in SurfacePoint b,
        in SurfacePoint c,
        in SurfacePoint d,
        CarMaterial material)
    {
        AddQuad(a, b, c, d, material);
        AddQuad(a.Mirror(), b.Mirror(), c.Mirror(), d.Mirror(), material);
    }

    /// <param name="center">The center of the box.</param>
    /// <param name="halfSize">Half of the edge lengths.</param>
    /// <param name="rotation">Turns the box around its center.</param>
    /// <param name="material">What it is made of.</param>
    public void AddBox(Vector3 center, Vector3 halfSize, Quaternion rotation, CarMaterial material)
    {
        for (var axis = 0; axis < 3; axis++)
        {
            for (var sign = -1f; sign <= 1f; sign += 2f)
            {
                var normal = GetAxis(axis) * sign;
                var right = GetAxis((axis + 1) % 3);
                var up = GetAxis((axis + 2) % 3);

                AddQuad(
                    GetCorner(normal - right - up),
                    GetCorner(normal + right - up),
                    GetCorner(normal + right + up),
                    GetCorner(normal - right + up),
                    material);

                SurfacePoint GetCorner(Vector3 corner) => new(
                    center + Vector3.Transform(corner * halfSize, rotation), Vector3.Transform(normal, rotation));
            }
        }
    }

    /// <summary>Adds the same box on the left and the right of the car.</summary>
    /// <param name="center">The center of the right box.</param>
    /// <param name="halfSize">Half of the edge lengths.</param>
    /// <param name="yaw">Turns the right box around the vertical axis in radians, the left one the other way.</param>
    /// <param name="material">What they are made of.</param>
    public void AddMirroredBox(Vector3 center, Vector3 halfSize, float yaw, CarMaterial material)
    {
        AddBox(center, halfSize, Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw), material);
        AddBox(
            center with { X = -center.X }, halfSize, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -yaw), material);
    }

    /// <summary>Adds a surface that is round around an axis, like a lamp or a pipe.</summary>
    /// <param name="center">Its origin.</param>
    /// <param name="rotation">Turns the axis, which points to +Z.</param>
    /// <param name="profile">
    /// Points along the axis with their radius, from the outer end to the inner one, and the material behind each.
    /// </param>
    /// <param name="segmentCount">The number of sides.</param>
    public void AddTurned(
        Vector3 center,
        Quaternion rotation,
        ReadOnlySpan<(float Along, float Radius, CarMaterial Material)> profile,
        int segmentCount = 20)
    {
        for (var i = 0; i < profile.Length - 1; i++)
        {
            var (start, end) = (profile[i], profile[i + 1]);
            var slope = Vector2.Normalize(new Vector2(end.Along - start.Along, start.Radius - end.Radius));

            for (var j = 0; j < segmentCount; j++)
            {
                AddQuad(
                    GetPoint(start.Along, start.Radius, j),
                    GetPoint(end.Along, end.Radius, j),
                    GetPoint(end.Along, end.Radius, j + 1),
                    GetPoint(start.Along, start.Radius, j + 1),
                    start.Material);
            }

            SurfacePoint GetPoint(float along, float radius, int segment)
            {
                var (sine, cosine) = MathF.SinCos(MathF.Tau * segment / segmentCount);

                return new SurfacePoint(
                    center + Vector3.Transform(new Vector3(cosine * radius, sine * radius, along), rotation),
                    Vector3.Transform(new Vector3(cosine * slope.X, sine * slope.X, slope.Y), rotation));
            }
        }
    }

    public void AddEllipsoid(Vector3 center, Vector3 halfSize, CarMaterial material)
    {
        const int ringCount = 8;
        const int segmentCount = 14;

        for (var i = 0; i < ringCount; i++)
        {
            for (var j = 0; j < segmentCount; j++)
            {
                AddQuad(GetPoint(i, j), GetPoint(i, j + 1), GetPoint(i + 1, j + 1), GetPoint(i + 1, j), material);
            }
        }

        SurfacePoint GetPoint(int ring, int segment)
        {
            var (height, radius) = MathF.SinCos(MathF.PI * ring / ringCount - MathF.PI / 2f);
            var (sine, cosine) = MathF.SinCos(MathF.Tau * segment / segmentCount);
            var direction = new Vector3(cosine * radius, height, sine * radius);

            return new SurfacePoint(center + direction * halfSize, Vector3.Normalize(direction / halfSize));
        }
    }

    /// <summary>Adds the same ellipsoid on the left and the right of the car.</summary>
    public void AddMirroredEllipsoid(Vector3 center, Vector3 halfSize, CarMaterial material)
    {
        AddEllipsoid(center, halfSize, material);
        AddEllipsoid(center with { X = -center.X }, halfSize, material);
    }

    /// <summary>Adds a ring around the Z axis, like a steering wheel.</summary>
    public void AddRing(Vector3 center, Quaternion rotation, float radius, float thickness, CarMaterial material)
    {
        ReadOnlySpan<(float Along, float Radius, CarMaterial Material)> profile =
        [
            (0f, radius - thickness, material), (-thickness, radius, material), (0f, radius + thickness, material),
            (thickness, radius, material), (0f, radius - thickness, material)
        ];

        AddTurned(center, rotation, profile);
    }

    private static Vector3 GetAxis(int index) =>
        index switch { 0 => Vector3.UnitX, 1 => Vector3.UnitY, _ => Vector3.UnitZ };

    private void AddVertex(in SurfacePoint point, CarMaterial material) =>
        vertices.Add(new CarVertex(
            point.Position, point.Normal, material.Color, material.Paint, material.Gloss, material.Lamp));
}
