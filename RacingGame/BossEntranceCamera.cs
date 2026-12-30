using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Progress;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>
/// Waits next to the player for Mara, cuts to her, races along with her, and circles low around her smoking tires
/// until both cars face each other.
/// </summary>
internal static class BossEntranceCamera
{
    // In seconds. The first shot shows her lights far away from next to the player, the second one follows her.
    private const float CutTime = 1.1f;

    // A tight picture, and a wide one while everything moves quickly. The vertical angles of view in radians.
    private const float FieldOfView = 44f * MathF.PI / 180f;
    private const float FastFieldOfView = 62f * MathF.PI / 180f;

    /// <param name="entrance">What to show.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="mara">Her car.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The camera and its vertical angle of view in radians.</returns>
    public static (Pose Pose, float FieldOfView) Get(
        BossEntrance entrance, Vehicle player, Vehicle mara, float interpolationAmount)
    {
        var origin = entrance.Stage.Position;
        var forward = Vector3.Transform(-Vector3.UnitZ, entrance.Stage.Orientation);
        var left = Vector3.Transform(-Vector3.UnitX, entrance.Stage.Orientation);
        var car = mara.GetInterpolatedPose(interpolationAmount).Position - origin;
        var own = player.Body.Pose.Position - origin;

        ReadOnlySpan<CameraKey> arrival =
        [
            new(0f, At(own, ahead: 3.6f, beside: 1.7f, height: 0.5f), At(own, ahead: -20f, beside: 0f, height: 0f)),
            new(CutTime, At(own, ahead: 0.6f, beside: 1.9f, height: 0f), At(own, ahead: -20f, beside: 0f, height: 0f))
        ];

        // She turns to the right, so her rear wheels smoke on the left.
        ReadOnlySpan<CameraKey> chase =
        [
            new(CutTime, At(car, ahead: 6f, beside: 1.9f, height: -0.05f), car),
            new(2.1f, At(car, ahead: 4.2f, beside: 2.3f, height: -0.05f), car),
            new(3f, At(car, ahead: 1.6f, beside: 3.9f, height: -0.1f), car),
            new(4.3f, At(default, ahead: -0.9f, beside: 4.1f, height: -0.15f), At(default, 0f, 1.1f, 0f)),
            new(5.6f, At(default, ahead: 2.7f, beside: 3f, height: 0f), At(default, 0f, 0.4f, 0.15f)),
            new(BossEntrance.Duration, At(own, ahead: 3.3f, beside: 1.7f, height: 0.75f), default)
        ];

        var time = MathF.Min(entrance.Time + interpolationAmount * PhysicsWorld.TimeStep, BossEntrance.Duration);
        var (position, target) = CameraPath.Interpolate(time < CutTime ? arrival : chase, time);
        var hurry = MathF.Exp(-MathF.Pow((time - BossEntrance.ApproachTime) / 0.9f, 2f));

        return (
            new Pose(origin + position, CameraPath.GetOrientation(target - position)),
            float.Lerp(FieldOfView, FastFieldOfView, hurry));

        // Ahead is where Mara comes to, beside is on her left.
        Vector3 At(Vector3 center, float ahead, float beside, float height) =>
            center + forward * ahead + left * beside + Vector3.UnitY * height;
    }
}
