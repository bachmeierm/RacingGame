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
    public Vector3 Up => Vector3.Cross(Right, Forward);

    public RoadSide GetSide(bool isLeft) => isLeft ? LeftSide : RightSide;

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
