using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Collects the triangles of a block. Positions are relative to the current building.</summary>
/// <param name="origin">The origin of the mesh.</param>
internal sealed class BuildingMeshBuilder(WorldPosition origin)
{
    // Keeps the glyphs in front of the box behind them.
    private const float SignGap = 0.02f;

    private const float ParapetHeight = 0.9f;
    private const float ParapetThickness = 0.3f;

    private static readonly Vector3 RoofColor = new(0.05f, 0.05f, 0.052f);
    private static readonly Vector3 SignColor = new(0.015f, 0.015f, 0.018f);

    private readonly List<BuildingVertex> vertices = [];
    private readonly List<ushort> indices = [];
    private Building current;

    public int VertexCount => vertices.Count;

    public BuildingMesh Build() => new(origin, [.. vertices], [.. indices]);

    public void Begin(in Building building)
    {
        current = building;
    }

    /// <summary>
    /// Adds the four outer walls from the foundation to the roof, or the ceiling of an arch if cars drive below.
    /// </summary>
    public void AddWalls(BuildingSurface surface, Vector3 color)
    {
        var bottom = -current.Foundation;

        if (current.Clearance > 0f)
        {
            bottom = current.Clearance;
            AddFlat(
                GetCorner(-1f, -1f, bottom), GetCorner(1f, -1f, bottom), GetCorner(1f, 1f, bottom),
                GetCorner(-1f, 1f, bottom), color * 0.6f);
        }

        AddWalls(surface, color, bottom, current.Height, inset: 0f);
    }

    /// <summary>Adds the four outer walls of a floor or several ones.</summary>
    /// <param name="surface">What they consist of.</param>
    /// <param name="color">Their color.</param>
    /// <param name="bottom">The lower end.</param>
    /// <param name="top">The upper end.</param>
    /// <param name="inset">How far they stand behind the outer walls.</param>
    public void AddWalls(BuildingSurface surface, Vector3 color, float bottom, float top, float inset)
    {
        for (var i = 0; i < 4; i++)
        {
            AddWall(GetCorner(i, inset), GetCorner(i + 1, inset), bottom, top, surface, color);
        }
    }

    /// <summary>Adds a flat roof.</summary>
    public void AddRoof(Vector3 color, float height, float inset = 0f) => AddFlat(
        At(GetCorner(0, inset), height), At(GetCorner(1, inset), height), At(GetCorner(2, inset), height),
        At(GetCorner(3, inset), height), color);

    /// <summary>Adds a flat roof with a low wall around it.</summary>
    /// <param name="color">The color of the wall.</param>
    /// <param name="height">The height of the roof.</param>
    /// <param name="inset">How far the wall stands behind the outer walls, negative for a cornice.</param>
    public void AddParapet(Vector3 color, float height, float inset = 0f)
    {
        AddRoof(RoofColor, height, inset);
        AddRing(color, height, height + ParapetHeight, inset, ParapetThickness);
    }

    /// <summary>Adds a frame around the building.</summary>
    /// <param name="color">Its color.</param>
    /// <param name="bottom">The lower end.</param>
    /// <param name="top">The upper end.</param>
    /// <param name="inset">How far its outer side is behind the outer walls, negative if it sticks out.</param>
    /// <param name="thickness">The distance between its outer and its inner side.</param>
    /// <param name="surface">What it consists of.</param>
    public void AddRing(
        Vector3 color,
        float bottom,
        float top,
        float inset,
        float thickness,
        BuildingSurface surface = BuildingSurface.Plain)
    {
        for (var i = 0; i < 4; i++)
        {
            var (left, right) = (GetCorner(i, inset), GetCorner(i + 1, inset));
            var (innerLeft, innerRight) = (GetCorner(i, inset + thickness), GetCorner(i + 1, inset + thickness));

            AddSurface([At(left, bottom), At(right, bottom), At(right, top), At(left, top)], color, surface);
            AddSurface([At(left, top), At(right, top), At(innerRight, top), At(innerLeft, top)], color, surface);
            AddSurface(
                [At(innerRight, bottom), At(innerLeft, bottom), At(innerLeft, top), At(innerRight, top)],
                color,
                surface);
            AddSurface(
                [At(right, bottom), At(left, bottom), At(innerLeft, bottom), At(innerRight, bottom)], color, surface);
        }
    }

    /// <param name="along">From -1 to 1 along the front.</param>
    /// <param name="ahead">From -1 at the back to 1 at the front.</param>
    /// <param name="height">The height above the floor.</param>
    public Vector3 GetCorner(float along, float ahead, float height) => new(
        along * (current.HalfWidth - current.Taper * (1f - ahead) / 2f), height, ahead * current.HalfDepth);

    public void AddBox(
        Vector3 center, Vector3 halfSize, Vector3 color, BuildingSurface surface = BuildingSurface.Plain)
    {
        Span<Vector3> corners = stackalloc Vector3[8];

        for (var i = 0; i < corners.Length; i++)
        {
            corners[i] = center + halfSize * new Vector3(
                (i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
        }

        AddSurface([corners[4], corners[5], corners[7], corners[6]], color, surface);
        AddSurface([corners[1], corners[0], corners[2], corners[3]], color, surface);
        AddSurface([corners[5], corners[1], corners[3], corners[7]], color, surface);
        AddSurface([corners[0], corners[4], corners[6], corners[2]], color, surface);
        AddSurface([corners[6], corners[7], corners[3], corners[2]], color, surface);
        AddSurface([corners[0], corners[1], corners[5], corners[4]], color, surface);
    }

    /// <summary>Adds the four sides of a bar between two points. Its ends stay open.</summary>
    public void AddBar(
        Vector3 start,
        Vector3 end,
        float halfThickness,
        Vector3 color,
        BuildingSurface surface = BuildingSurface.Plain)
    {
        var along = Vector3.Normalize(end - start);
        var reference = MathF.Abs(along.Y) > 0.9f ? Vector3.UnitZ : Vector3.UnitY;
        var right = Vector3.Normalize(Vector3.Cross(along, reference)) * halfThickness;
        var up = Vector3.Cross(right, along);
        ReadOnlySpan<Vector3> corners = [right + up, up - right, -right - up, right - up];

        for (var i = 0; i < corners.Length; i++)
        {
            var (from, to) = (corners[i], corners[(i + 1) % corners.Length]);
            AddSurface([start + to, start + from, end + from, end + to], color, surface);
        }
    }

    /// <summary>Adds a cylinder with both ends.</summary>
    /// <param name="start">The middle of one end.</param>
    /// <param name="end">The middle of the other end.</param>
    /// <param name="radius">The distance of its edges to the middle.</param>
    /// <param name="color">Its color.</param>
    public void AddCylinder(Vector3 start, Vector3 end, float radius, Vector3 color)
    {
        const int sideCount = 12;

        var along = Vector3.Normalize(end - start);
        var reference = MathF.Abs(along.Y) > 0.9f ? Vector3.UnitZ : Vector3.UnitY;
        var right = Vector3.Normalize(Vector3.Cross(along, reference)) * radius;
        var up = Vector3.Cross(right, along);
        Span<Vector3> corners = stackalloc Vector3[sideCount];

        for (var i = 0; i < sideCount; i++)
        {
            var (sine, cosine) = MathF.SinCos(i * MathF.Tau / sideCount);
            corners[i] = right * cosine - up * sine;
        }

        Span<Vector3> front = stackalloc Vector3[sideCount];
        Span<Vector3> back = stackalloc Vector3[sideCount];

        for (var i = 0; i < sideCount; i++)
        {
            var (from, to) = (corners[i], corners[(i + 1) % sideCount]);
            AddFlat(start + to, start + from, end + from, end + to, color);
            front[i] = end + corners[sideCount - 1 - i];
            back[i] = start + corners[i];
        }

        AddSurface(front, color, BuildingSurface.Plain);
        AddSurface(back, color, BuildingSurface.Plain);
    }

    /// <summary>Adds a pyramid without its lower side.</summary>
    /// <param name="center">The middle of the lower side.</param>
    /// <param name="halfWidth">Half of the length of its sides.</param>
    /// <param name="height">Its height.</param>
    /// <param name="color">Its color.</param>
    public void AddSpire(Vector3 center, float halfWidth, float height, Vector3 color)
    {
        ReadOnlySpan<Vector3> corners = [new(-1f, 0f, 1f), new(1f, 0f, 1f), new(1f, 0f, -1f), new(-1f, 0f, -1f)];

        for (var i = 0; i < corners.Length; i++)
        {
            AddTriangle(
                center + corners[i] * halfWidth,
                center + corners[(i + 1) % corners.Length] * halfWidth,
                center + Vector3.UnitY * height,
                color);
        }
    }

    /// <summary>Adds a dark box with glyphs on both of its large sides.</summary>
    public void AddSign(in BuildingSign sign)
    {
        AddBox(sign.Center, sign.HalfSize, SignColor);

        // The large sides are either those of X or those of Z.
        var isBlade = sign.HalfSize.X < sign.HalfSize.Z;
        var up = new Vector3(0f, sign.HalfSize.Y, 0f);

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            var normal = (isBlade ? Vector3.UnitX : Vector3.UnitZ) * side;
            var right = Vector3.Cross(Vector3.UnitY, normal) * (isBlade ? sign.HalfSize.Z : sign.HalfSize.X);
            var middle = sign.Center + normal * ((isBlade ? sign.HalfSize.X : sign.HalfSize.Z) + SignGap);
            var size = new Vector2(right.Length(), sign.HalfSize.Y) * 2f;
            var surface = sign.HasOrnaments ? BuildingSurface.OrnamentSign : BuildingSurface.Sign;
            var first = vertices.Count;

            Add(middle - right - up, normal, sign.Color, Vector2.Zero, size, surface);
            Add(middle + right - up, normal, sign.Color, size with { Y = 0f }, size, surface);
            Add(middle + right + up, normal, sign.Color, size, size, surface);
            Add(middle - right + up, normal, sign.Color, size with { X = 0f }, size, surface);
            AddIndices(first, 4);
        }
    }

    /// <summary>Adds a surface without a pattern.</summary>
    public void AddFlat(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color) =>
        AddSurface([a, b, c, d], color, BuildingSurface.Plain);

    /// <summary>Adds a part of a tiled roof, whose first edge is the lowest.</summary>
    public void AddQuad(
        Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color, BuildingSurface surface = BuildingSurface.Tiles) =>
        AddSurface([a, b, c, d], color, surface);

    public void AddTriangle(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 color,
        BuildingSurface surface = BuildingSurface.Plain) => AddSurface([a, b, c], color, surface);

    private static Vector3 At(Vector3 corner, float height) => corner with { Y = height };

    /// <param name="index">0 for the left corner of the front, then to the right around the building.</param>
    /// <param name="inset">The distance to the walls.</param>
    private Vector3 GetCorner(int index, float inset)
    {
        var side = index % 4 is 0 or 3 ? -1f : 1f;
        var ahead = index % 4 < 2 ? 1f : -1f;
        var slope = current.Taper / (2f * current.HalfDepth);
        var corner = GetCorner(side, ahead * (1f - inset / current.HalfDepth), height: 0f);
        var halfWidth = MathF.Max(MathF.Abs(corner.X) - inset * MathF.Sqrt(1f + slope * slope), 0f);

        return corner with { X = halfWidth * side };
    }

    private void AddWall(
        Vector3 left, Vector3 right, float from, float to, BuildingSurface surface, Vector3 color)
    {
        var bottom = new Vector3(0f, from, 0f);
        var top = new Vector3(0f, to, 0f);
        var width = Vector3.Distance(left, right);
        var size = new Vector2(width, to);
        var normal = Vector3.Normalize(Vector3.Cross(right - left, Vector3.UnitY));
        var first = vertices.Count;

        Add(left + bottom, normal, color, new Vector2(0f, bottom.Y), size, surface);
        Add(right + bottom, normal, color, new Vector2(width, bottom.Y), size, surface);
        Add(right + top, normal, color, new Vector2(width, top.Y), size, surface);
        Add(left + top, normal, color, new Vector2(0f, top.Y), size, surface);
        AddIndices(first, 4);
    }

    private void AddSurface(ReadOnlySpan<Vector3> corners, Vector3 color, BuildingSurface surface)
    {
        var normal = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]));
        var along = Vector3.Normalize(corners[1] - corners[0]);
        var up = Vector3.Cross(normal, along);
        var first = vertices.Count;

        foreach (var corner in corners)
        {
            var offset = corner - corners[0];
            var place = new Vector2(Vector3.Dot(offset, along), Vector3.Dot(offset, up));

            // Dirt begins at the ground, which is far below.
            Add(
                corner,
                normal,
                color,
                place + new Vector2(0f, current.Height),
                new Vector2(0f, current.Height),
                surface);
        }

        AddIndices(first, corners.Length);
    }

    private void Add(
        Vector3 position,
        Vector3 normal,
        Vector3 color,
        Vector2 place,
        Vector2 size,
        BuildingSurface surface) =>
        vertices.Add(new BuildingVertex(
            current.Position - origin + Rotate(position),
            Rotate(normal),
            color,
            place,
            size,
            surface,
            current.Seed));

    private Vector3 Rotate(Vector3 vector) =>
        current.Side * vector.X + current.Front * vector.Z + new Vector3(0f, vector.Y, 0f);

    /// <summary>Connects the last corners, which lie in a plane.</summary>
    private void AddIndices(int first, int count)
    {
        for (var i = 1; i < count - 1; i++)
        {
            indices.Add(checked((ushort)first));
            indices.Add(checked((ushort)(first + i)));
            indices.Add(checked((ushort)(first + i + 1)));
        }
    }
}
