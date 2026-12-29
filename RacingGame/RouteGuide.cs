using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Races;

namespace RacingGame;

/// <summary>Finds the way that the maps show. Does not allocate once it is created.</summary>
/// <param name="location">Where the player is.</param>
internal sealed class RouteGuide(PlayerLocation location)
{
    /// <summary>The way that is still ahead of the player. Empty without a race.</summary>
    public MapRoute Route { get; } = new(location.Map);

    /// <summary>Must be called whenever the place of the player was found.</summary>
    /// <param name="race">The duel, or null if there is none.</param>
    /// <param name="sprint">The sprint, or null if there is none.</param>
    public void Update(Race? race, SprintRace? sprint)
    {
        if (sprint?.Current is { Phase: not SprintPhase.Finished } current)
        {
            var gates = sprint.Course.Gates[current.PlayerGate..];
            Route.Start(location.Place, gates[0].Place);

            for (var i = 1; i < gates.Length; i++)
            {
                Route.Continue(gates[i].Place);
            }
        }
        else if (race?.Duel is { Phase: DuelPhase.Countdown or DuelPhase.Racing } &&
                 location.Map.Approach is { } canyon)
        {
            Route.Start(location.Place, new MapPlace(canyon, race.FinishSample));
        }
        else
        {
            Route.Clear();
        }
    }
}
