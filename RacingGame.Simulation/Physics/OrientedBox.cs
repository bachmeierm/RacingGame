using System.Diagnostics;
using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>A box for collision tests, relative to a point near the collision.</summary>
internal readonly struct OrientedBox(Vector3 center, Quaternion orientation, Vector3 halfSize)
{
    private readonly Vector3 axisX = Vector3.Transform(Vector3.UnitX, orientation);
    private readonly Vector3 axisY = Vector3.Transform(Vector3.UnitY, orientation);
    private readonly Vector3 axisZ = Vector3.Transform(Vector3.UnitZ, orientation);

    public Vector3 Center { get; } = center;

    public Vector3 HalfSize { get; } = halfSize;

    public Vector3 GetAxis(int index) => index switch
    {
        0 => axisX,
        1 => axisY,
        2 => axisZ,
        _ => throw new UnreachableException()
    };

    /// <returns>Half of the length that the box covers on an axis.</returns>
    public float ProjectOnto(Vector3 axis) =>
        HalfSize.X * MathF.Abs(Vector3.Dot(axisX, axis)) +
        HalfSize.Y * MathF.Abs(Vector3.Dot(axisY, axis)) +
        HalfSize.Z * MathF.Abs(Vector3.Dot(axisZ, axis));

    /// <returns>The center of the edge along the given axis that lies farthest in the given direction.</returns>
    public Vector3 GetSupportEdge(int edgeAxis, Vector3 direction)
    {
        var result = Center;

        for (var i = 0; i < 3; i++)
        {
            if (i != edgeAxis)
            {
                var axis = GetAxis(i);
                result += axis * MathF.CopySign(HalfSize[i], Vector3.Dot(axis, direction));
            }
        }

        return result;
    }
}
