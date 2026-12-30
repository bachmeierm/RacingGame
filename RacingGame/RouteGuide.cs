using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Races;

namespace RacingGame;

/// <summary>Finds the way that the maps show. Does not allocate once it is created.</summary>
/// <param name="location">Where the player is.</param>
internal sealed class RouteGuide(PlayerLocation location)
{
    // Closer to the target in meters, the player has reached it.
    private const float ArrivalDistance = 25f;

    private MapPlace? target;

    /// <summary>The way that is still ahead of the player. Empty without a race and a target.</summary>
    public MapRoute Route { get; } = new(location.Map);

    /// <summary>Whether the way leads through a race instead of to the target.</summary>
    public bool IsInRace { get; private set; }

    /// <summary>Where the player wants to go, or null.</summary>
    public WorldPosition? Target => target is { } place ? GetPosition(place) : null;

    /// <summary>Sets the target to the closest street, or removes it. A race comes first.</summary>
    /// <param name="position">A place on the map, so its height does not count.</param>
    public void SetTarget(WorldPosition? position) =>
        target = position is { } wanted ? location.Map.FindFromAbove(wanted, Vector3.UnitX) : null;

    /// <summary>Must be called whenever the place of the player was found.</summary>
    /// <param name="race">The duel, or null if there is none.</param>
    /// <param name="streetRace">The race in the city, or null if there is none.</param>
    public void Update(Race? race, StreetRace? streetRace)
    {
        if (Target is { } position && (position - location.Position).Length() < ArrivalDistance)
        {
            target = null;
        }

        IsInRace = true;

        if (streetRace is { Phase: not StreetRacePhase.Finished })
        {
            // A lap is enough, because the next ones use the same streets.
            var course = streetRace.Course;
            var end = Math.Min(streetRace.PlayerGate + course.GatesPerLap, course.Gates.Length);
            var gates = course.Gates[streetRace.PlayerGate..end];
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
        else if (target is { } wanted)
        {
            IsInRace = false;
            Route.Start(location.Place, GetCloserDirection(wanted));
        }
        else
        {
            IsInRace = false;
            Route.Clear();
        }
    }

    /// <summary>The target can be reached from both ends of its street.</summary>
    private MapPlace GetCloserDirection(MapPlace place)
    {
        var map = location.Map;
        var opposite = map.GetOpposite(place);

        return GetDistance(opposite) < GetDistance(place) ? opposite : place;

        // The player may turn around, too.
        float GetDistance(MapPlace end) => Math.Min(
            map.GetDistance(location.Place, end), map.GetDistance(map.GetOpposite(location.Place), end));
    }

    private WorldPosition GetPosition(MapPlace place) => location.Map.Ways[place.Way].GetSample(place.Sample).Center;
}
