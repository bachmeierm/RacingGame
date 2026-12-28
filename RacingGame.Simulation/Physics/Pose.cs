using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <param name="Position">The center in the world.</param>
/// <param name="Orientation">The rotation from local space to world space.</param>
public readonly record struct Pose(WorldPosition Position, Quaternion Orientation)
{
    /// <param name="from">The result for 0.</param>
    /// <param name="to">The result for 1.</param>
    /// <param name="amount">Between 0 and 1.</param>
    public static Pose Interpolate(in Pose from, in Pose to, float amount) => new(
        from.Position + (to.Position - from.Position) * amount,
        Quaternion.Slerp(from.Orientation, to.Orientation, amount));
}
