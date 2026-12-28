using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// Finds contacts between a box and a triangle of a mesh. Works like <see cref="BoxCollision"/>, but only accepts
/// contact normals that the surface around the triangle can have.
/// </summary>
/// <remarks>
/// On its own, a triangle can be hit from the side. Inside of a smooth surface that is impossible, but a box that
/// slides over it and sinks in by a hair would find such a contact at every edge and get stuck. The leaning limits of
/// <see cref="Triangle"/> rule that out.
/// </remarks>
internal static class TriangleCollision
{
    // Clipping a triangle against four planes or a quad against three adds at most one corner per plane.
    private const int MaxClippedCorners = 8;

    // The face gives several stable contacts, so everything else must be clearly better.
    private const float FaceAdvantage = 0.001f;

    private const float MinCrossLengthSquared = 1e-6f;

    // In radians. Absorbs rounding for normals that match the one of a neighbor behind an edge that sticks out.
    private const float LeanTolerance = 0.01f;

    // Points closer than this are on the edge or the same point.
    private const float PointTolerance = 0.0001f;

    /// <param name="box">The movable box. Its center must be the origin.</param>
    /// <param name="triangle">The triangle.</param>
    /// <param name="margin">The largest separation that still creates a contact.</param>
    /// <param name="contacts">Receives the contacts.</param>
    public static void Collide(in OrientedBox box, in Triangle triangle, float margin, ref ContactList contacts)
    {
        var height = -Vector3.Dot(triangle.A, triangle.Normal);
        var faceSeparation = height - box.ProjectOnto(triangle.Normal);

        // A box behind the surface belongs to the other side of a wall.
        if (height < 0f || faceSeparation > margin)
        {
            return;
        }

        var best = new Candidate(triangle.Normal, faceSeparation + FaceAdvantage, Feature.TriangleFace, 0, 0);

        if (!TestBoxAxes(box, triangle, margin, ref best) || !TestEdges(box, triangle, margin, ref best))
        {
            return;
        }

        if (best.Feature == Feature.TriangleFace || !IsPossible(triangle, best.Normal))
        {
            AddTriangleFaceContacts(box, triangle, margin, ref contacts);
        }
        else if (best.Feature == Feature.BoxFace)
        {
            AddBoxFaceContacts(box, triangle, best, margin, ref contacts);
        }
        else
        {
            AddEdgeContact(box, triangle, best, ref contacts);
        }
    }

    /// <returns>False if one of the axes separates the box from the triangle.</returns>
    private static bool TestBoxAxes(in OrientedBox box, in Triangle triangle, float margin, ref Candidate best)
    {
        for (var i = 0; i < 3; i++)
        {
            var (normal, separation) = GetSeparation(box, triangle, box.GetAxis(i));

            if (separation > margin)
            {
                return false;
            }

            if (separation > best.Separation)
            {
                best = new Candidate(normal, separation, Feature.BoxFace, i, 0);
            }
        }

        return true;
    }

    /// <returns>False if one of the axes separates the box from the triangle.</returns>
    private static bool TestEdges(in OrientedBox box, in Triangle triangle, float margin, ref Candidate best)
    {
        for (var edge = 0; edge < 3; edge++)
        {
            var corner = triangle.GetCorner(edge);
            var direction = triangle.GetCorner(edge + 1) - corner;
            var opposite = triangle.GetCorner(edge + 2);

            for (var i = 0; i < 3; i++)
            {
                var axis = Vector3.Cross(direction, box.GetAxis(i));

                // Parallel edges are covered by the faces.
                if (axis.LengthSquared() < MinCrossLengthSquared * direction.LengthSquared())
                {
                    continue;
                }

                var (normal, separation) = GetSeparation(box, triangle, Vector3.Normalize(axis));

                if (separation > margin)
                {
                    return false;
                }

                // The edge can only touch the box if the rest of the triangle lies behind it.
                var isOutermost = Vector3.Dot(opposite - corner, normal) <= 0f;

                if (isOutermost && separation > best.Separation)
                {
                    best = new Candidate(normal, separation, Feature.Edges, i, edge);
                }
            }
        }

        return true;
    }

    /// <returns>The direction of the axis from the triangle to the box, and the distance between them.</returns>
    private static (Vector3 Normal, float Separation) GetSeparation(
        in OrientedBox box,
        in Triangle triangle,
        Vector3 axis)
    {
        var a = Vector3.Dot(triangle.A, axis);
        var b = Vector3.Dot(triangle.B, axis);
        var c = Vector3.Dot(triangle.C, axis);
        var above = -MathF.Max(a, MathF.Max(b, c));
        var below = MathF.Min(a, MathF.Min(b, c));
        var extent = box.ProjectOnto(axis);

        return above > below ? (axis, above - extent) : (-axis, below - extent);
    }

    /// <returns>True if the surface around the triangle can push in this direction.</returns>
    private static bool IsPossible(in Triangle triangle, Vector3 normal)
    {
        var alongNormal = Vector3.Dot(normal, triangle.Normal);
        var leansOutwards = false;

        for (var edge = 0; edge < 3; edge++)
        {
            var outward = Vector3.Dot(normal, triangle.GetOutward(edge));

            if (outward <= 0f)
            {
                continue;
            }

            var maxLean = triangle.MaxLeans[edge];

            if (maxLean == 0f || MathF.Atan2(outward, alongNormal) > maxLean + LeanTolerance)
            {
                return false;
            }

            leansOutwards = true;
        }

        return leansOutwards || alongNormal > 0f;
    }

    /// <summary>Uses the part of the closest box face that lies above the triangle.</summary>
    private static void AddTriangleFaceContacts(
        in OrientedBox box,
        in Triangle triangle,
        float margin,
        ref ContactList contacts)
    {
        Span<Vector3> corners = stackalloc Vector3[MaxClippedCorners];
        Span<Vector3> clipped = stackalloc Vector3[MaxClippedCorners];
        Span<Vector3> boxCorners = stackalloc Vector3[4];
        box.GetFaceTowards(-triangle.Normal, boxCorners);
        boxCorners.CopyTo(corners);
        var count = boxCorners.Length;

        for (var edge = 0; edge < 3; edge++)
        {
            var outward = triangle.GetOutward(edge);
            var limit = Vector3.Dot(triangle.GetCorner(edge), outward);

            count = PolygonClipping.Clip(corners[..count], outward, limit, clipped);
            clipped[..count].CopyTo(corners);
        }

        foreach (var corner in corners[..count])
        {
            var separation = Vector3.Dot(corner - triangle.A, triangle.Normal);

            if (separation <= margin && IsNeeded(corner, triangle, boxCorners))
            {
                contacts.Merge(new Contact(corner, triangle.Normal, separation, triangle.Piece, triangle.IsLoose));
            }
        }
    }

    /// <summary>
    /// Sorts out points that only exist because the surface is divided into triangles. Where it continues flat or bends
    /// inwards, the corners of the box carry it. More points would distribute the friction unevenly and turn the box.
    /// </summary>
    private static bool IsNeeded(Vector3 point, in Triangle triangle, ReadOnlySpan<Vector3> boxCorners)
    {
        foreach (var corner in boxCorners)
        {
            if (Vector3.DistanceSquared(point, corner) < PointTolerance * PointTolerance)
            {
                return true;
            }
        }

        var isOnInnerEdge = false;

        for (var edge = 0; edge < 3; edge++)
        {
            if (Vector3.Dot(point - triangle.GetCorner(edge), triangle.GetOutward(edge)) < -PointTolerance)
            {
                continue;
            }

            if (triangle.MaxLeans[edge] > 0f)
            {
                return true;
            }

            isOnInnerEdge = true;
        }

        return !isOnInnerEdge;
    }

    /// <summary>Uses the part of the triangle that lies in front of a box face.</summary>
    private static void AddBoxFaceContacts(
        in OrientedBox box,
        in Triangle triangle,
        in Candidate best,
        float margin,
        ref ContactList contacts)
    {
        Span<Vector3> corners = stackalloc Vector3[MaxClippedCorners];
        Span<Vector3> clipped = stackalloc Vector3[MaxClippedCorners];
        corners[0] = triangle.A;
        corners[1] = triangle.B;
        corners[2] = triangle.C;
        var count = 3;

        for (var i = 0; i < 3; i++)
        {
            if (i != best.BoxAxis)
            {
                var side = box.GetAxis(i);
                count = PolygonClipping.Clip(corners[..count], side, box.HalfSize[i], clipped);
                count = PolygonClipping.Clip(clipped[..count], -side, box.HalfSize[i], corners);
            }
        }

        foreach (var corner in corners[..count])
        {
            var separation = -Vector3.Dot(corner, best.Normal) - box.HalfSize[best.BoxAxis];

            if (separation <= margin)
            {
                contacts.Merge(new Contact(corner, best.Normal, separation, triangle.Piece, triangle.IsLoose));
            }
        }
    }

    private static void AddEdgeContact(
        in OrientedBox box,
        in Triangle triangle,
        in Candidate best,
        ref ContactList contacts)
    {
        var corner = triangle.GetCorner(best.TriangleEdge);
        var edge = triangle.GetCorner(best.TriangleEdge + 1) - corner;
        var edgeLength = edge.Length();
        var direction = edge / edgeLength;
        var boxDirection = box.GetAxis(best.BoxAxis);
        var boxEdge = box.GetSupportEdge(best.BoxAxis, -best.Normal);

        // The closest points of two lines.
        var between = corner - boxEdge;
        var cosine = Vector3.Dot(boxDirection, direction);
        var along = (Vector3.Dot(between, boxDirection) - cosine * Vector3.Dot(between, direction)) /
                    (1f - cosine * cosine);
        var alongTriangle = cosine * along - Vector3.Dot(between, direction);
        var length = box.HalfSize[best.BoxAxis];

        // Edges that do not touch yet and pass each other sideways never will. A contact would stop the box in midair.
        if (best.Separation > 0f &&
            (MathF.Abs(along) > length + PointTolerance ||
             alongTriangle < -PointTolerance ||
             alongTriangle > edgeLength + PointTolerance))
        {
            return;
        }

        var point = boxEdge + boxDirection * Math.Clamp(along, -length, length);

        contacts.Merge(new Contact(point, best.Normal, best.Separation, triangle.Piece, triangle.IsLoose));
    }

    private enum Feature
    {
        TriangleFace,
        BoxFace,
        Edges
    }

    /// <param name="Normal">Points from the triangle to the box.</param>
    /// <param name="Separation">The distance along the normal.</param>
    /// <param name="Feature">What touches.</param>
    /// <param name="BoxAxis">The axis of the box face or box edge.</param>
    /// <param name="TriangleEdge">The edge of the triangle, only for edges.</param>
    private readonly record struct Candidate(
        Vector3 Normal,
        float Separation,
        Feature Feature,
        int BoxAxis,
        int TriangleEdge);
}
