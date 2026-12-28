using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>The cross-section of a road at one place.</summary>
/// <param name="Center">The middle of the surface.</param>
/// <param name="Forward">The direction of the road.</param>
/// <param name="Right">The direction across the surface, including the banking.</param>
/// <param name="Width">The distance between the barriers in meters.</param>
/// <param name="Distance">The distance from the start along the center line in meters.</param>
/// <param name="LeftBarrier">The barrier on the left up to the next sample.</param>
/// <param name="RightBarrier">The barrier on the right up to the next sample.</param>
/// <param name="LeftSlopeWidth">The distance in meters over which the terrain on the left blends into the road.</param>
/// <param name="RightSlopeWidth">The same distance on the right.</param>
public readonly record struct RoadSample(
    WorldPosition Center,
    Vector3 Forward,
    Vector3 Right,
    float Width,
    float Distance,
    RoadBarrier LeftBarrier,
    RoadBarrier RightBarrier,
    float LeftSlopeWidth,
    float RightSlopeWidth)
{
    public Vector3 Up => Vector3.Cross(Right, Forward);

    public RoadBarrier GetBarrier(bool isLeft) => isLeft ? LeftBarrier : RightBarrier;

    /// <returns>The pose of something that stands on the center line and looks along the road.</returns>
    public Pose GetPose(float height)
    {
        var up = Up;
        var rotation = new Matrix4x4(
            Right.X, Right.Y, Right.Z, 0f,
            up.X, up.Y, up.Z, 0f,
            -Forward.X, -Forward.Y, -Forward.Z, 0f,
            0f, 0f, 0f, 1f);

        return new Pose(Center + up * height, Quaternion.CreateFromRotationMatrix(rotation));
    }
}
