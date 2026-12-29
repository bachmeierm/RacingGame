using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>
/// What a guardrail consists of: beams that face the road and posts behind them. Together they are as thick and as high
/// as the closed shape that cars collide with. The gap below the beams is only visible.
/// </summary>
public static class GuardrailShape
{
    public const float BeamHeight = 0.4f;
    public const float BeamDepth = 0.1f;

    private const int SamplesPerPost = 2;
    private const float PostWidth = 0.1f;
    private const float PostDepth = RoadProfile.GuardrailThickness - BeamDepth;

    // How far the posts end below the top of the beams.
    private const float PostTopDistance = 0.05f;
    private const float PostHeight = RoadProfile.GuardrailHeight - PostTopDistance;

    /// <returns>True if there is a post between a sample and the next one.</returns>
    public static bool HasPost(int index) => index % SamplesPerPost == 0;

    /// <returns>The beam between a sample and the next one.</returns>
    public static (Pose Pose, Vector3 HalfSize) GetBeam(ReadOnlySpan<RoadSample> samples, in RoadBody body, int index)
    {
        var top = GetTop(samples, body, index, out var length);

        return (
            Move(top, new Vector3(PostDepth / 2f, -BeamHeight / 2f, 0f)),
            new Vector3(BeamDepth, BeamHeight, length) / 2f);
    }

    /// <returns>The post in the middle between a sample and the next one.</returns>
    public static (Pose Pose, Vector3 HalfSize) GetPost(ReadOnlySpan<RoadSample> samples, in RoadBody body, int index)
    {
        var top = GetTop(samples, body, index, out _);

        return (
            Move(top, new Vector3(-BeamDepth / 2f, -PostTopDistance - PostHeight / 2f, 0f)),
            new Vector3(PostDepth, PostHeight, PostWidth) / 2f);
    }

    /// <returns>The middle of the upper side between a sample and the next one. X points towards the road.</returns>
    private static Pose GetTop(ReadOnlySpan<RoadSample> samples, in RoadBody body, int index, out float length)
    {
        var origin = samples[index].Center;
        var near = GetTop(samples, body, index, origin);
        var far = GetTop(samples, body, index + 1, origin);
        var forward = Vector3.Normalize(far - near);
        var right = Vector3.Normalize(Vector3.Cross(forward, samples[index].Up + samples[index + 1].Up));
        var orientation = body.IsLeft
            ? RoadSample.GetOrientation(forward, right)
            : RoadSample.GetOrientation(-forward, -right);

        length = (far - near).Length();
        return new Pose(origin + (near + far) / 2f, orientation);
    }

    private static Vector3 GetTop(ReadOnlySpan<RoadSample> samples, in RoadBody body, int index, WorldPosition origin)
    {
        Span<Vector3> corners = stackalloc Vector3[RoadProfile.MaxCornerCount];
        RoadProfile.GetCorners(body, samples, index, origin, corners);

        return (corners[0] + corners[1]) / 2f;
    }

    private static Pose Move(in Pose pose, Vector3 offset) =>
        pose with { Position = pose.Position + Vector3.Transform(offset, pose.Orientation) };
}
