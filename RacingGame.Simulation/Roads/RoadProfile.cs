using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>
/// The solid shapes that follow a road: the slab that cars drive on and the barriers at its sides. Collision and
/// rendering use the same corners.
/// </summary>
public static class RoadProfile
{
    /// <summary>The most corners that a cross-section can have.</summary>
    public const int MaxCornerCount = 6;

    /// <summary>The sides of the slab that form the surface: left shoulder, lanes and right shoulder.</summary>
    public const int SurfaceSideCount = 3;

    public const float GuardrailHeight = 0.9f;

    public const float GuardrailThickness = 0.2f;

    // The slab continues below the barriers, and their lower edge lies inside of it. Flush edges would catch cars.
    private const float EdgeWidth = 0.4f;
    private const float SlabThickness = 0.5f;

    private const int SlabCornerCount = 6;

    // The sides of the slab are slanted, so that cars can get back onto the road from the terrain.
    private const float SideWidth = 1f;

    private const float BuriedHeight = 0.25f;

    // Where a guardrail meets a rock face, it bends away from the road and ends deep inside of the rock. The rock in
    // turn ends inside of the guardrail. An end near the surface would catch cars that scrape along. At the ends of
    // the road, where another road may continue, both step back as well.
    private const int GuardrailOverlap = 5;
    private const int RockOverlap = 1;
    private const float GuardrailBend = 0.05f;

    /// <returns>The distance from the center line to the edge of the slab.</returns>
    public static float GetSurfaceEdge(in RoadSample sample, bool isLeft) =>
        GetBarrierDistance(sample, isLeft) + EdgeWidth;

    /// <returns>The distance from the center line within which all corners on one side lie.</returns>
    public static float GetReach(in RoadSample sample, bool isLeft) =>
        sample.Structure == RoadStructure.Tunnel
            ? GetBarrierDistance(sample, isLeft) + TunnelProfile.WallThickness
            : sample.GetSide(isLeft).Barrier == RoadBarrier.Rock
            ? GetBarrierDistance(sample, isLeft) + RockFace.MaxDepth
            : GetSurfaceEdge(sample, isLeft) + SideWidth;

    /// <summary>Gets the height of the slab including its slanted sides.</summary>
    /// <param name="sample">The sample that is closest to the position.</param>
    /// <param name="x">The position in meters.</param>
    /// <param name="z">The position in meters.</param>
    /// <param name="height">The height in the world, only valid on the slab.</param>
    /// <returns>False beside the slab and beyond the ends of the road.</returns>
    public static bool TryGetSurfaceHeight(in RoadSample sample, double x, double z, out double height)
    {
        var up = sample.Up;
        var offset = new Vector3((float)(x - sample.Center.X), 0f, (float)(z - sample.Center.Z));

        // Moves straight up or down onto the plane of the sample.
        offset.Y = -(offset.X * up.X + offset.Z * up.Z) / up.Y;

        var across = Vector3.Dot(offset, sample.Right);
        var beyondEdge = MathF.Max(MathF.Abs(across) - GetSurfaceEdge(sample, isLeft: across < 0f), 0f);
        height = sample.Center.Y + offset.Y - SlabThickness * beyondEdge / SideWidth;

        return beyondEdge <= SideWidth && MathF.Abs(Vector3.Dot(offset, sample.Forward)) <= Road.SampleDistance;
    }

    /// <returns>True if there is a strip beside the lanes between two samples.</returns>
    public static bool HasShoulder(in RoadSample near, in RoadSample far, bool isLeft) =>
        near.GetSide(isLeft).ShoulderWidth > 0f || far.GetSide(isLeft).ShoulderWidth > 0f;

    /// <returns>The slab and one body for each part of the road with the same kind of barrier.</returns>
    public static List<RoadBody> GetBodies(ReadOnlySpan<RoadSample> samples)
    {
        var last = samples.Length - 1;
        var result = new List<RoadBody> { new(RoadShape.Slab, IsLeft: false, First: 0, last) };

        foreach (var isLeft in (ReadOnlySpan<bool>)[true, false])
        {
            var first = 0;

            // The barrier of a sample reaches up to the next one, so the last sample has none.
            for (var i = 1; i <= last; i++)
            {
                var shape = GetShape(samples[first], isLeft);

                if (i < last && GetShape(samples[i], isLeft) == shape)
                {
                    continue;
                }

                if (shape != null)
                {
                    result.Add(CreateBarrier(samples, shape.Value, isLeft, first, i));
                }

                first = i;
            }
        }

        AddCeilings(samples, result);

        return result;
    }

    private static void AddCeilings(ReadOnlySpan<RoadSample> samples, List<RoadBody> result)
    {
        for (var first = 0; first < samples.Length - 1; first++)
        {
            if (samples[first].Structure != RoadStructure.Tunnel)
            {
                continue;
            }

            var last = first + 1;

            while (last < samples.Length - 1 && samples[last].Structure == RoadStructure.Tunnel)
            {
                last++;
            }

            result.Add(new RoadBody(RoadShape.TunnelCeiling, IsLeft: false, first, last));
            first = last;
        }
    }

    private static float GetBarrierDistance(in RoadSample sample, bool isLeft) =>
        sample.Width / 2f + sample.GetSide(isLeft).ShoulderWidth;

    /// <returns>The same shape for all guardrails, because a joint between two bodies would catch cars.</returns>
    private static RoadShape? GetShape(in RoadSample sample, bool isLeft) =>
        sample.Structure == RoadStructure.Tunnel
            ? RoadShape.TunnelWall
            : sample.GetSide(isLeft).Barrier switch
            {
                RoadBarrier.None => null,
                RoadBarrier.Rock => RoadShape.Rock,
                _ => RoadShape.Guardrail
            };

    /// <returns>True if one of the shapes is a guardrail that leads into the other one.</returns>
    private static bool Overlaps(RoadShape shape, RoadShape? neighbor) =>
        shape == RoadShape.Guardrail
            ? neighbor is RoadShape.Rock or RoadShape.TunnelWall
            : neighbor == RoadShape.Guardrail;

    private static RoadBody CreateBarrier(
        ReadOnlySpan<RoadSample> samples,
        RoadShape shape,
        bool isLeft,
        int first,
        int last)
    {
        var overlap = shape == RoadShape.Guardrail ? GuardrailOverlap : RockOverlap;
        var end = samples.Length - 1;

        var hasFirstOverlap = first > 0 && Overlaps(shape, GetShape(samples[first - 1], isLeft));
        var hasLastOverlap = last < end && Overlaps(shape, GetShape(samples[last], isLeft));
        var firstOverlap = hasFirstOverlap ? Math.Min(overlap, first) : 0;
        var lastOverlap = hasLastOverlap ? Math.Min(overlap, end - last) : 0;
        var freeLength = Math.Min(GuardrailOverlap, (last - first) / 2);

        return new RoadBody(
            shape,
            isLeft,
            first - firstOverlap,
            last + lastOverlap,
            first == 0 ? freeLength : firstOverlap,
            last == end ? freeLength : lastOverlap);
    }

    /// <summary>Gets a cross-section with clockwise corners when looking along the road.</summary>
    /// <remarks>All corners are visible from the last one, so triangles around it fill the cross-section.</remarks>
    /// <param name="body">One of the bodies of the road.</param>
    /// <param name="samples">The road.</param>
    /// <param name="index">The index of a sample that belongs to the body.</param>
    /// <param name="origin">The origin of the result.</param>
    /// <param name="corners">Receives the corners. Needs room for <see cref="MaxCornerCount"/>.</param>
    /// <returns>The number of corners, which is the same everywhere on the body.</returns>
    public static int GetCorners(
        in RoadBody body,
        ReadOnlySpan<RoadSample> samples,
        int index,
        WorldPosition origin,
        Span<Vector3> corners)
    {
        ref readonly var sample = ref samples[index];
        var side = GetBarrierDistance(sample, body.IsLeft);
        var outline = (stackalloc Vector2[MaxCornerCount]);
        int count;

        // X is the distance to the right of the center line, Y the height above the road.
        switch (body.Shape)
        {
            case RoadShape.Slab:
                var leftEdge = -GetSurfaceEdge(sample, isLeft: true);
                var rightEdge = GetSurfaceEdge(sample, isLeft: false);
                outline[0] = new Vector2(leftEdge, 0f);
                outline[1] = new Vector2(-sample.Width / 2f, 0f);
                outline[2] = new Vector2(sample.Width / 2f, 0f);
                outline[3] = new Vector2(rightEdge, 0f);
                outline[4] = new Vector2(rightEdge + SideWidth, -SlabThickness);
                outline[5] = new Vector2(leftEdge - SideWidth, -SlabThickness);
                count = SlabCornerCount;
                break;

            case RoadShape.Guardrail:
                var inside = side + GuardrailBend * Math.Max(0, -body.GetDistanceToEnd(index));
                var outside = inside + GuardrailThickness;
                var (left, right) = body.IsLeft ? (-outside, -inside) : (inside, outside);
                outline[0] = new Vector2(left, GuardrailHeight);
                outline[1] = new Vector2(right, GuardrailHeight);
                outline[2] = new Vector2(right, -BuriedHeight);
                outline[3] = new Vector2(left, -BuriedHeight);
                count = 4;
                break;

            case RoadShape.Rock:
                count = RockFace.CornerCount;
                RockFace.GetCorners(sample.Distance, body.GetDistanceToEnd(index), outline);
                PlaceRock(outline[..count], side, body.IsLeft);
                break;

            case RoadShape.TunnelWall:
                count = 4;
                TunnelProfile.GetWall(side, body.IsLeft, body.GetDistanceToEnd(index), outline);
                break;

            case RoadShape.TunnelCeiling:
                count = 4;
                TunnelProfile.GetCeiling(
                    GetBarrierDistance(sample, isLeft: true),
                    GetBarrierDistance(sample, isLeft: false),
                    body.GetDistanceToEnd(index),
                    outline);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(body), body.Shape, message: null);
        }

        var center = sample.Center - origin;
        var up = sample.Up;

        for (var i = 0; i < count; i++)
        {
            corners[i] = center + sample.Right * outline[i].X + up * outline[i].Y;
        }

        return count;
    }

    /// <returns>One mesh from all bodies, with the pieces of <see cref="BreakableRails"/>.</returns>
    public static TriangleMesh CreateCollision(Road road)
    {
        var origin = road.Samples[road.Samples.Length / 2].Center;
        var surface = CreateSurface(road, origin, isClosed: true);

        return new TriangleMesh(origin, surface.Vertices, surface.Indices, surface.IsLoose, surface.Pieces);
    }

    /// <summary>Creates the triangles of all bodies, with the pieces of <see cref="BreakableRails"/>.</summary>
    /// <param name="road">The road.</param>
    /// <param name="origin">The origin of the result.</param>
    /// <param name="isClosed">Whether the slab has a face at each end. Without, it can join another surface.</param>
    internal static RoadSurface CreateSurface(Road road, WorldPosition origin, bool isClosed)
    {
        var samples = road.Samples;
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        var isLoose = new List<bool>();
        var pieces = new List<int>();
        var railPieces = BreakableRails.GetPieces(samples);
        Span<Vector3> corners = stackalloc Vector3[MaxCornerCount];

        foreach (var body in GetBodies(samples))
        {
            var first = vertices.Count;
            var count = 0;

            for (var i = body.First; i <= body.Last; i++)
            {
                count = GetCorners(body, samples, i, origin, corners);
                vertices.AddRange(corners[..count]);
            }

            var hasEnds = isClosed || body.Shape != RoadShape.Slab;
            Connect(first, body.Last - body.First + 1, count, hasEnds, indices);
            AddPieces(body, count, hasEnds, railPieces, pieces);

            if (body.Shape == RoadShape.Slab)
            {
                AddLooseShoulders(samples, isLoose);
            }
        }

        // All other triangles are firm.
        isLoose.AddRange(new bool[indices.Count / 3 - isLoose.Count]);

        return new RoadSurface([.. vertices], [.. indices], [.. isLoose], [.. pieces]);
    }

    /// <summary>Adds one value for each triangle of a body, in the order of <see cref="Connect"/>.</summary>
    private static void AddPieces(
        in RoadBody body,
        int cornerCount,
        bool hasEnds,
        List<RailPiece> railPieces,
        List<int> result)
    {
        var numbers = new int[body.Last - body.First];
        Array.Fill(numbers, TriangleMesh.NoPiece);

        foreach (var piece in railPieces)
        {
            if (piece.Body == body)
            {
                numbers.AsSpan(piece.First - body.First, piece.Last - piece.First).Fill(piece.Number);
            }
        }

        foreach (var number in numbers)
        {
            result.AddRange(Enumerable.Repeat(number, cornerCount * 2));
        }

        for (var corner = 0; hasEnds && corner < cornerCount - 2; corner++)
        {
            result.AddRange([numbers[0], numbers[^1]]);
        }
    }

    /// <summary>Adds one value for each triangle around the slab, in the order of <see cref="Connect"/>.</summary>
    private static void AddLooseShoulders(ReadOnlySpan<RoadSample> samples, List<bool> isLoose)
    {
        for (var i = 0; i < samples.Length - 1; i++)
        {
            for (var side = 0; side < SlabCornerCount; side++)
            {
                var isLeft = side == 0;
                var isShoulder = isLeft || side == SurfaceSideCount - 1;
                var isLooseSide = isShoulder &&
                                  HasShoulder(samples[i], samples[i + 1], isLeft) &&
                                  samples[i].GetSide(isLeft).Shoulder != RoadShoulder.Hatched;

                isLoose.AddRange([isLooseSide, isLooseSide]);
            }
        }
    }

    /// <summary>Moves the corners to their side of the road.</summary>
    private static void PlaceRock(Span<Vector2> corners, float side, bool isLeft)
    {
        foreach (ref var corner in corners)
        {
            corner.X = isLeft ? -side - corner.X : side + corner.X;
        }

        if (isLeft)
        {
            // Mirroring has turned the order around. The bottom of the back must stay the last corner.
            corners[..^1].Reverse();
        }
    }

    /// <summary>Creates the surface around consecutive cross-sections.</summary>
    private static void Connect(int first, int crossSections, int cornerCount, bool hasEnds, List<int> indices)
    {
        var last = first + (crossSections - 1) * cornerCount;

        for (var i = first; i < last; i += cornerCount)
        {
            for (var corner = 0; corner < cornerCount; corner++)
            {
                var a = i + corner;
                var b = i + (corner + 1) % cornerCount;

                indices.AddRange([a, b, b + cornerCount, a, b + cornerCount, a + cornerCount]);
            }
        }

        for (var corner = 0; hasEnds && corner < cornerCount - 2; corner++)
        {
            var center = cornerCount - 1;
            indices.AddRange([first + center, first + corner + 1, first + corner]);
            indices.AddRange([last + center, last + corner, last + corner + 1]);
        }
    }
}
