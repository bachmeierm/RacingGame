using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Progress;

namespace RacingGame;

/// <summary>Marks the corners of the hideout and shows it from afar.</summary>
internal static class HideoutMarker
{
    /// <summary>The number of boxes.</summary>
    public const int Count = 5;

    private static readonly Vector3 Glow = new(0.3f, 3f, 1f);

    /// <param name="hideout">The place to mark.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="target">Receives <see cref="Count"/> boxes.</param>
    public static void Write(Hideout hideout, WorldPosition cameraPosition, Span<BoxInstance> target)
    {
        var pose = hideout.Pose;
        var center = pose.Position - cameraPosition;

        for (var i = 0; i < Count - 1; i++)
        {
            var corner = new Vector3(
                i % 2 == 0 ? -Hideout.HalfWidth : Hideout.HalfWidth,
                0f,
                i < 2 ? -Hideout.HalfLength : Hideout.HalfLength);
            target[i] = GlowingPost.Create(
                center + Vector3.Transform(corner, pose.Orientation), pose.Orientation, Glow);
        }

        target[Count - 1] = GlowingPost.CreateBeam(center, pose.Orientation, Glow);
    }
}
