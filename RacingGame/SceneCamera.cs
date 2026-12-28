using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Physics;

namespace RacingGame;

internal static class SceneCamera
{
    /// <param name="pose">The position and orientation of the camera.</param>
    /// <param name="fieldOfView">The vertical angle of view in radians.</param>
    public static CameraView CreateView(in Pose pose, float fieldOfView) => new(
        pose.Orientation,
        fieldOfView,
        new Vector3(
            WrapToGroundPattern(pose.Position.X), (float)pose.Position.Y, WrapToGroundPattern(pose.Position.Z)));

    private static float WrapToGroundPattern(double value) =>
        (float)Math.IEEERemainder(value, CameraView.GroundPatternSize);
}
