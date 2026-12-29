using RacingGame.Simulation.Navigation;

namespace RacingGame.Simulation.Races;

/// <summary>A race that waits for the player at its start.</summary>
/// <param name="Plan">Its rules.</param>
/// <param name="Course">Its gates.</param>
public sealed record StreetRaceEvent(StreetRacePlan Plan, RaceCourse Course)
{
    public WorldPosition Start => Course.Gates[0].Pose.Position;

    /// <exception cref="ArgumentException">The plan is wrong, or the streets do not allow its course.</exception>
    public static StreetRaceEvent Create(RoadMap map, StreetRacePlan plan)
    {
        plan.Validate();
        var lapCount = plan.Kind == StreetRaceKind.Circuit ? plan.Laps : 0;

        return new StreetRaceEvent(plan, new RaceCourse(map, plan.Points, lapCount));
    }
}
