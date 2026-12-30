using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>The cross-section of a road at one place.</summary>
/// <param name="Center">The middle of the surface.</param>
/// <param name="Forward">The direction of the road.</param>
/// <param name="Right">The direction across the surface, including the banking.</param>
/// <param name="Width">The width of all lanes in meters, without the shoulders.</param>
/// <param name="Distance">The distance from the start along the center line in meters.</param>
/// <param name="LeftSide">What lies on the left of the lanes.</param>
/// <param name="RightSide">What lies on the right of the lanes.</param>
public readonly record struct RoadSample(
    WorldPosition Center,
    Vector3 Forward,
    Vector3 Right,
    float Width,
    float Distance,
    RoadSide LeftSide,
    RoadSide RightSide)
{
    // Higher than the center of any car.
    private const float MaxHeightAboveSurface = 2f;

    /// <summary>What carries the road up to the next cross-section.</summary>
    public RoadStructure Structure { get; init; }

    public Vector3 Up => Vector3.Cross(Right, Forward);

    public RoadSide GetSide(bool isLeft) => isLeft ? LeftSide : RightSide;

    /// <returns>True if a position lies on the lanes or the shoulders of this part of the road.</returns>
    public bool IsOnSurface(WorldPosition position)
    {
        var offset = position - Center;
        var across = Vector3.Dot(offset, Right);

        return MathF.Abs(across) <= RoadProfile.GetSurfaceEdge(this, isLeft: across < 0f) &&
               MathF.Abs(Vector3.Dot(offset, Forward)) <= Road.SampleDistance &&
               MathF.Abs(Vector3.Dot(offset, Up)) <= MaxHeightAboveSurface;
    }

    /// <returns>The pose of something that stands on the center line and looks along the road.</returns>
    public Pose GetPose(float height)
    {
        return new Pose(Center + Up * height, GetOrientation(Forward, Right));
    }

    /// <returns>The rotation to two directions that are perpendicular to each other.</returns>
    internal static Quaternion GetOrientation(Vector3 forward, Vector3 right)
    {
        var up = Vector3.Cross(right, forward);
        var rotation = new Matrix4x4(
            right.X, right.Y, right.Z, 0f,
            up.X, up.Y, up.Z, 0f,
            -forward.X, -forward.Y, -forward.Z, 0f,
            0f, 0f, 0f, 1f);

        return Quaternion.CreateFromRotationMatrix(rotation);
    }
}
