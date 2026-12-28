using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// Finds contacts between two boxes. The separating axis theorem yields the direction of the contact, then either the
/// touching faces are clipped against each other or the closest points of two edges are used.
/// </summary>
internal static class BoxCollision
{
    // Clipping a quad against four planes adds at most one corner per plane.
    private const int MaxClippedCorners = 8;

    // Faces give several stable contacts, so an edge must be clearly better.
    private const float EdgeAdvantage = 0.001f;

    private const float MinCrossLengthSquared = 1e-6f;

    /// <param name="body">The movable box, its center is the origin of the contact offsets.</param>
    /// <param name="obstacle">The immovable box.</param>
    /// <param name="margin">The largest separation that still creates a contact.</param>
    /// <param name="contacts">Receives the contacts.</param>
    public static void Collide(
        in OrientedBox body,
        in OrientedBox obstacle,
        float margin,
        ref ContactList contacts)
    {
        var best = new SeparatingAxis(Vector3.Zero, float.NegativeInfinity, 0, 0);
        var isObstacleFace = false;

        for (var i = 0; i < 3; i++)
        {
            if (!TestAxis(body, obstacle, body.GetAxis(i), i, 0, margin, advantage: 0f, ref best, out _))
            {
                return;
            }
        }

        for (var i = 0; i < 3; i++)
        {
            if (!TestAxis(
                    body, obstacle, obstacle.GetAxis(i), 0, i, margin, advantage: 0f, ref best, out var isBetter))
            {
                return;
            }

            isObstacleFace |= isBetter;
        }

        var isEdge = false;

        for (var i = 0; i < 3; i++)
        {
            for (var j = 0; j < 3; j++)
            {
                var axis = Vector3.Cross(body.GetAxis(i), obstacle.GetAxis(j));

                // Parallel edges are covered by the faces.
                if (axis.LengthSquared() < MinCrossLengthSquared)
                {
                    continue;
                }

                // After the first edge the advantage over the faces is already part of the best separation.
                var advantage = isEdge ? 0f : EdgeAdvantage;

                if (!TestAxis(
                        body, obstacle, Vector3.Normalize(axis), i, j, margin, advantage, ref best, out var isBetter))
                {
                    return;
                }

                isEdge |= isBetter;
            }
        }

        if (isEdge)
        {
            AddEdgeContact(body, obstacle, best, ref contacts);
        }
        else if (isObstacleFace)
        {
            AddFaceContacts(obstacle, best.ObstacleAxis, best.Normal, body, best.Normal, margin, ref contacts);
        }
        else
        {
            AddFaceContacts(body, best.BodyAxis, -best.Normal, obstacle, best.Normal, margin, ref contacts);
        }
    }

    /// <returns>False if the boxes are farther apart than the margin.</returns>
    private static bool TestAxis(
        in OrientedBox body,
        in OrientedBox obstacle,
        Vector3 axis,
        int bodyAxis,
        int obstacleAxis,
        float margin,
        float advantage,
        ref SeparatingAxis best,
        out bool isBetter)
    {
        var distance = Vector3.Dot(body.Center - obstacle.Center, axis);
        var separation = MathF.Abs(distance) - body.ProjectOnto(axis) - obstacle.ProjectOnto(axis);

        isBetter = separation > best.Separation + advantage;

        if (isBetter)
        {
            best = new SeparatingAxis(distance < 0f ? -axis : axis, separation, bodyAxis, obstacleAxis);
        }

        return separation <= margin;
    }

    private static void AddEdgeContact(
        in OrientedBox body,
        in OrientedBox obstacle,
        in SeparatingAxis axis,
        ref ContactList contacts)
    {
        var bodyDirection = body.GetAxis(axis.BodyAxis);
        var obstacleDirection = obstacle.GetAxis(axis.ObstacleAxis);
        var bodyEdge = body.GetSupportEdge(axis.BodyAxis, -axis.Normal);
        var obstacleEdge = obstacle.GetSupportEdge(axis.ObstacleAxis, axis.Normal);

        // The closest point of two lines, limited to the length of the edge.
        var between = obstacleEdge - bodyEdge;
        var cosine = Vector3.Dot(bodyDirection, obstacleDirection);
        var along = (Vector3.Dot(between, bodyDirection) - cosine * Vector3.Dot(between, obstacleDirection)) /
                    (1f - cosine * cosine);
        var length = body.HalfSize[axis.BodyAxis];
        var point = bodyEdge + bodyDirection * Math.Clamp(along, -length, length);

        contacts.Add(new Contact(point - body.Center, axis.Normal, axis.Separation));
    }

    /// <summary>
    /// Clips the face of the incident box that points to the reference face against the sides of the reference box.
    /// </summary>
    /// <param name="reference">The box whose face defines the contact normal.</param>
    /// <param name="referenceAxis">The axis of the reference face.</param>
    /// <param name="outward">The normal of the reference face, pointing out of the reference box.</param>
    /// <param name="incident">The other box.</param>
    /// <param name="contactNormal">The normal from the obstacle to the body.</param>
    /// <param name="margin">The largest separation that still creates a contact.</param>
    /// <param name="contacts">Receives the contacts.</param>
    private static void AddFaceContacts(
        in OrientedBox reference,
        int referenceAxis,
        Vector3 outward,
        in OrientedBox incident,
        Vector3 contactNormal,
        float margin,
        ref ContactList contacts)
    {
        Span<Vector3> corners = stackalloc Vector3[MaxClippedCorners];
        Span<Vector3> clipped = stackalloc Vector3[MaxClippedCorners];
        GetFaceTowards(incident, -outward, corners);
        var count = 4;

        for (var i = 0; i < 3; i++)
        {
            if (i == referenceAxis)
            {
                continue;
            }

            var side = reference.GetAxis(i);
            var center = Vector3.Dot(reference.Center, side);

            count = Clip(corners[..count], side, center + reference.HalfSize[i], clipped);
            count = Clip(clipped[..count], -side, -center + reference.HalfSize[i], corners);
        }

        // Offsets are relative to the body, which is one of the two boxes.
        var bodyCenter = Vector3.Dot(contactNormal, outward) > 0f ? incident.Center : reference.Center;

        foreach (var corner in corners[..count])
        {
            var separation = Vector3.Dot(corner - reference.Center, outward) - reference.HalfSize[referenceAxis];

            if (separation <= margin)
            {
                contacts.Add(new Contact(corner - bodyCenter, contactNormal, separation));
            }
        }
    }

    /// <summary>Gets the four corners of the face whose normal is closest to the direction.</summary>
    private static void GetFaceTowards(in OrientedBox box, Vector3 direction, Span<Vector3> corners)
    {
        var faceAxis = 0;
        var bestAlignment = 0f;

        for (var i = 0; i < 3; i++)
        {
            var alignment = Vector3.Dot(box.GetAxis(i), direction);

            if (MathF.Abs(alignment) > MathF.Abs(bestAlignment))
            {
                faceAxis = i;
                bestAlignment = alignment;
            }
        }

        var u = (faceAxis + 1) % 3;
        var v = (faceAxis + 2) % 3;
        var center = box.Center + box.GetAxis(faceAxis) * MathF.CopySign(box.HalfSize[faceAxis], bestAlignment);
        var edgeU = box.GetAxis(u) * box.HalfSize[u];
        var edgeV = box.GetAxis(v) * box.HalfSize[v];

        corners[0] = center - edgeU - edgeV;
        corners[1] = center + edgeU - edgeV;
        corners[2] = center + edgeU + edgeV;
        corners[3] = center - edgeU + edgeV;
    }

    /// <summary>Keeps the part of a convex polygon with dot(point, normal) &lt;= limit.</summary>
    /// <returns>The number of corners written to the output.</returns>
    private static int Clip(ReadOnlySpan<Vector3> polygon, Vector3 normal, float limit, Span<Vector3> output)
    {
        var count = 0;

        for (var i = 0; i < polygon.Length; i++)
        {
            var current = polygon[i];
            var next = polygon[(i + 1) % polygon.Length];
            var currentDistance = Vector3.Dot(current, normal) - limit;
            var nextDistance = Vector3.Dot(next, normal) - limit;

            if (currentDistance <= 0f)
            {
                output[count++] = current;
            }

            if (currentDistance <= 0f != nextDistance <= 0f)
            {
                output[count++] = Vector3.Lerp(current, next, currentDistance / (currentDistance - nextDistance));
            }
        }

        return count;
    }

    /// <param name="Normal">The axis, pointing from the obstacle to the body.</param>
    /// <param name="Separation">The distance between the boxes on this axis.</param>
    /// <param name="BodyAxis">The axis of the body that created it.</param>
    /// <param name="ObstacleAxis">The axis of the obstacle that created it.</param>
    private readonly record struct SeparatingAxis(Vector3 Normal, float Separation, int BodyAxis, int ObstacleAxis);
}
