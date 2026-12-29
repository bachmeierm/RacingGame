using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Progress;

namespace RacingGame;

/// <summary>
/// Four glowing posts around the hideout and a beam of light that shows it from afar. Cars drive through.
/// </summary>
internal static class HideoutMarker
{
    /// <summary>The number of boxes.</summary>
    public const int Count = 5;

    private const float PostHeight = 0.9f;
    private const float PostWidth = 0.08f;
    private const float BeamHeight = 40f;
    private const float BeamWidth = 0.12f;

    // The beam starts above the cars.
    private const float BeamStart = 5f;

    private static readonly Vector3 Color = new(0.02f, 0.1f, 0.05f);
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
                PostHeight / 2f,
                i < 2 ? -Hideout.HalfLength : Hideout.HalfLength);
            target[i] = Create(
                center + Vector3.Transform(corner, pose.Orientation), PostWidth, PostHeight, pose.Orientation);
        }

        target[Count - 1] = Create(
            center + Vector3.UnitY * (BeamStart + BeamHeight / 2f), BeamWidth, BeamHeight, pose.Orientation);
    }

    private static BoxInstance Create(Vector3 center, float width, float height, Quaternion orientation) =>
        new(center, orientation, new Vector3(width / 2f, height / 2f, width / 2f), Color, Color, Glow, Reflection: 0f);
}
