using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Races;

namespace RacingGame;

/// <summary>Marks the start of the sprint, and during a race the next gate of the player.</summary>
internal static class SprintMarker
{
    /// <summary>The most boxes at the same time.</summary>
    public const int MaxCount = 4;

    private static readonly Vector3 Glow = new(3f, 1f, 0.15f);

    /// <param name="race">What to mark.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="target">Receives the boxes.</param>
    /// <returns>Their number.</returns>
    public static int Write(SprintRace race, WorldPosition cameraPosition, Span<BoxInstance> target)
    {
        if (race.Current is { Phase: SprintPhase.Finished })
        {
            return 0;
        }

        var gate = race.Course.Gates[race.Current?.PlayerGate ?? 0];
        var orientation = gate.Pose.Orientation;
        var center = gate.Pose.Position - cameraPosition;
        var side = Vector3.Transform(Vector3.UnitX, orientation) * gate.HalfWidth;

        // Beams on both sides show the way through a gate from afar.
        target[0] = GlowingPost.Create(center - side, orientation, Glow);
        target[1] = GlowingPost.Create(center + side, orientation, Glow);
        target[2] = GlowingPost.CreateBeam(center - side, orientation, Glow);
        target[3] = GlowingPost.CreateBeam(center + side, orientation, Glow);

        return MaxCount;
    }
}
