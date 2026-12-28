using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Physics;

namespace RacingGame;

internal static class SceneCamera
{
    private const float VerticalFieldOfView = 60f * MathF.PI / 180f;

    public static CameraView CreateView(in Pose pose) => new(
        pose.Orientation,
        VerticalFieldOfView,
        new Vector3(
            WrapToGroundPattern(pose.Position.X), (float)pose.Position.Y, WrapToGroundPattern(pose.Position.Z)));

    private static float WrapToGroundPattern(double value) =>
        (float)Math.IEEERemainder(value, CameraView.GroundPatternSize);
}
