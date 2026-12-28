using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>A solid surface seen from its front, relative to a point near the collision.</summary>
/// <param name="A">The first corner. Seen from the front, the corners are counterclockwise.</param>
/// <param name="B">The second corner.</param>
/// <param name="C">The third corner.</param>
/// <param name="Normal">The normal of the front.</param>
/// <param name="MaxLeans">
/// How far the normal of a contact may lean over the edges AB, BC and CA in radians. It is the angle to the normal of
/// the neighbor behind an edge that sticks out. An edge that is flat or bends inwards cannot be hit from the side, so
/// it does not allow any leaning.
/// </param>
internal readonly record struct Triangle(Vector3 A, Vector3 B, Vector3 C, Vector3 Normal, Vector3 MaxLeans)
{
    /// <param name="index">0 for A, 1 for B, 2 for C. 3 is A again.</param>
    public Vector3 GetCorner(int index) => (index % 3) switch
    {
        0 => A,
        1 => B,
        _ => C
    };

    /// <param name="edge">0 for AB, 1 for BC, 2 for CA.</param>
    /// <returns>The direction in the plane that leaves the triangle over the edge.</returns>
    public Vector3 GetOutward(int edge) =>
        Vector3.Normalize(Vector3.Cross(GetCorner(edge + 1) - GetCorner(edge), Normal));

    public Triangle Move(Vector3 offset) => this with { A = A + offset, B = B + offset, C = C + offset };
}
