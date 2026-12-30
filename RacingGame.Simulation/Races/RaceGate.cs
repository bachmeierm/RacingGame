using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation.Races;

/// <summary>A line across a street.</summary>
/// <param name="Place">The place on the map in the direction of the race.</param>
/// <param name="Pose">The middle of the street, facing in the direction of the race.</param>
/// <param name="HalfWidth">Half of the width of the gate in meters.</param>
public readonly record struct RaceGate(MapPlace Place, Pose Pose, float HalfWidth)
{
    // A car at 300 km/h moves 0.35 m in a step, so nobody jumps over the gate.
    private const float HalfDepth = 3f;

    public bool Contains(WorldPosition position)
    {
        var place = Vector3.Transform(position - Pose.Position, Quaternion.Conjugate(Pose.Orientation));

        return MathF.Abs(place.X) < HalfWidth && MathF.Abs(place.Z) < HalfDepth &&
               MathF.Abs(place.Y) < RoadLevel.MaxHeightDifference;
    }
}
