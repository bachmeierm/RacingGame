using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Buildings;
using RacingGame.Simulation.Progress;

namespace RacingGame;

/// <summary>Shows the moving gate of the hideout and marks the building from afar.</summary>
internal static class HideoutView
{
    /// <summary>The largest number of boxes.</summary>
    public const int MaxCount = SlatCount + 1;

    private const int SlatCount = 16;
    private const float SlatHeight = Workshop.GateHeight / SlatCount;
    private const float SlatHalfThickness = 0.05f;

    // Every slat leaves a dark line to the next one.
    private const float SlatGap = 0.012f;

    private static readonly Vector3 GateColor = new(0.16f, 0.17f, 0.2f);
    private static readonly Vector3 HandleColor = new(0.5f, 0.36f, 0.02f);
    private static readonly Vector3 Glow = new(0.3f, 3f, 1f);

    /// <param name="hideout">The place to show.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="target">Receives the boxes.</param>
    /// <returns>The number of boxes.</returns>
    public static int Write(Hideout hideout, WorldPosition cameraPosition, Span<BoxInstance> target)
    {
        var pose = hideout.Pose;
        var floor = pose.Position - cameraPosition;
        target[0] = GlowingPost.CreateBeam(floor + Vector3.UnitY * Workshop.RoofHeight, pose.Orientation, Glow);
        var count = 1;

        for (var i = 0; i < SlatCount; i++)
        {
            var height = (i + 0.5f) * SlatHeight + hideout.GateOpening * Workshop.GateHeight;

            if (height > Workshop.GateHeight)
            {
                // The rest is on the drum.
                break;
            }

            var place = new Vector3(0f, height, Workshop.WallThickness / 2f - Workshop.HalfDepth);
            target[count++] = new BoxInstance(
                floor + Vector3.Transform(place, pose.Orientation),
                pose.Orientation,
                new Vector3(Workshop.GateHalfWidth, SlatHeight / 2f - SlatGap, SlatHalfThickness),
                i == 0 ? HandleColor : GateColor);
        }

        return count;
    }
}
