using RacingGame.Rendering;
using RacingGame.Simulation.Physics;

namespace RacingGame;

internal static class SceneCamera
{
    /// <param name="pose">The position and orientation of the camera.</param>
    /// <param name="fieldOfView">The vertical angle of view in radians.</param>
    public static CameraView CreateView(in Pose pose, float fieldOfView) =>
        new(pose.Orientation, fieldOfView, pose.Position.X, pose.Position.Y, pose.Position.Z);
}
