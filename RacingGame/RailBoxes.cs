using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame;

/// <summary>The look of the breakable guardrails and their loose parts.</summary>
internal static class RailBoxes
{
    private static readonly Vector3 Yellow = new(0.85f, 0.5f, 0.02f);
    private static readonly Vector3 Black = new(0.015f, 0.015f, 0.018f);

    private static readonly Vector3 Post = new(0.06f, 0.06f, 0.065f);

    /// <param name="part">The part to draw.</param>
    /// <param name="pose">Where it is now.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    public static BoxInstance CreateInstance(in RailPart part, in Pose pose, WorldPosition cameraPosition)
    {
        var position = pose.Position - cameraPosition;

        return part.IsPost
            ? new BoxInstance(position, pose.Orientation, part.HalfSize, Post)
            : new BoxInstance(
                position,
                pose.Orientation,
                part.HalfSize,
                Yellow,
                Black,
                Emission: Vector3.Zero,
                Reflection: 0f);
    }
}
