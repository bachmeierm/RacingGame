using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>
/// Watches a crash from low beside the road. It chooses the side with the most room and slowly circles around the car.
/// </summary>
internal sealed class ActionCamera
{
    private const float Distance = 6.5f;
    private const float TargetHeight = 0.35f;

    // The camera keeps this distance to surfaces in meters. After an obstacle it moves back at this speed in m/s.
    private const float SurfaceDistance = 0.4f;
    private const float ReturnSpeed = 6f;

    // In radians and rad/s.
    private const float Pitch = 11f * MathF.PI / 180f;
    private const float CircleSpeed = 0.22f;
    private const float FieldOfView = 46f * MathF.PI / 180f;

    // How quickly the camera follows the car. It lags behind, so that the car flies through the picture.
    private const float FollowRate = 7f;

    // Angles between the way of the car and the direction from the car to the camera, best ones first.
    private static readonly float[] Angles = [0.7f, -0.7f, 1.3f, -1.3f, 2.2f, -2.2f, MathF.PI];

    private WorldPosition center;
    private float yaw;
    private float turn;
    private float freeDistance;

    /// <summary>Whether it shows something instead of the usual camera.</summary>
    public bool IsActive { get; private set; }

    /// <summary>The pose of the camera and its vertical angle of view in radians. Only valid while it is active.</summary>
    public (Pose Pose, float FieldOfView) View { get; private set; }

    /// <param name="world">The camera does not enter its surfaces.</param>
    /// <param name="target">Where the car is.</param>
    /// <param name="direction">Where it is going.</param>
    public void Start(GameWorld world, WorldPosition target, Vector3 direction)
    {
        IsActive = true;
        center = target;
        var way = MathF.Atan2(direction.X, direction.Z);
        freeDistance = 0f;

        foreach (var angle in Angles)
        {
            var distance = GetFreeDistance(world, GetDirection(way + angle));

            // A small gain is not worth a worse view.
            if (distance > freeDistance + 1f)
            {
                (freeDistance, yaw, turn) = (distance, way + angle, MathF.CopySign(CircleSpeed, angle));
            }
        }
    }

    public void Stop() => IsActive = false;

    /// <summary>Must be called in every frame while it is active.</summary>
    /// <param name="world">The camera does not enter its surfaces.</param>
    /// <param name="target">Where the car is drawn.</param>
    /// <param name="realTime">The time since the last frame in seconds. The camera also circles in slow motion.</param>
    /// <param name="gameTime">The time that has passed in the game.</param>
    public void Update(GameWorld world, WorldPosition target, float realTime, float gameTime)
    {
        center += (target - center) * (1f - MathF.Exp(-FollowRate * gameTime));
        yaw += turn * realTime;
        freeDistance = MathF.Min(freeDistance + ReturnSpeed * realTime, GetFreeDistance(world, GetDirection(yaw)));

        var position = center + Vector3.UnitY * TargetHeight + GetDirection(yaw) * freeDistance;
        var orientation = CameraPath.GetOrientation(target + Vector3.UnitY * TargetHeight - position);
        View = (new Pose(position, orientation), FieldOfView);
    }

    /// <returns>From the car to the camera.</returns>
    private static Vector3 GetDirection(float yaw) =>
        Vector3.Transform(Vector3.UnitZ, Quaternion.CreateFromYawPitchRoll(yaw, -Pitch, 0f));

    private float GetFreeDistance(GameWorld world, Vector3 direction) =>
        world.TryCastRay(center + Vector3.UnitY * TargetHeight, direction, Distance + SurfaceDistance, out var hit)
            ? MathF.Max(hit.Distance - SurfaceDistance, 0f)
            : Distance;
}
