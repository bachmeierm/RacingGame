using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Races;

/// <summary>Offers races at fixed places in the city and puts all cars at their start.</summary>
public sealed class StreetRaces
{
    /// <summary>The most opponents in a race.</summary>
    public const int MaxOpponentCount = 3;

    // How long the result is visible in seconds.
    private const float ResultTime = 5f;

    // The player starts a race when they stand within this distance from the start in meters.
    private const float StartDistance = 8f;
    private const float StopSpeed = 2f;

    // Two cars stand next to each other. The first ones are this far behind the line, and the rows this far apart.
    private const float LineDistance = 3f;
    private const float RowDistance = 8f;

    // Nobody else may be this close to the starting places in meters.
    private const float FreeDistance = 6f;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly Vehicle[] opponents;
    private readonly StreetRaceEvent[] events;
    private readonly StreetRaceSettings settings;
    private readonly WorldPosition[] positions = new WorldPosition[1 + MaxOpponentCount];
    private StreetRacer[] racers = [];

    /// <param name="map">The streets.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="opponents">The cars to race against. They are only in the world while they are needed.</param>
    /// <param name="events">All races.</param>
    /// <param name="settings">The rules.</param>
    public StreetRaces(
        RoadMap map,
        GameWorld world,
        Vehicle player,
        ReadOnlySpan<Vehicle> opponents,
        ReadOnlySpan<StreetRaceEvent> events,
        StreetRaceSettings settings)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(opponents.Length, MaxOpponentCount);
        this.map = map;
        this.world = world;
        this.player = player;
        this.settings = settings;
        this.opponents = opponents.ToArray();
        this.events = events.ToArray();

        foreach (var opponent in opponents)
        {
            opponent.Deactivate();
        }
    }

    public ReadOnlySpan<StreetRaceEvent> Events => events;

    /// <summary>The cars of the opponents. Only some of them are active.</summary>
    public ReadOnlySpan<Vehicle> Opponents => opponents;

    /// <summary>The current race, or null.</summary>
    public StreetRace? Current { get; private set; }

    /// <summary>The event of the current race, or of the last one. Null before the first race.</summary>
    public StreetRaceEvent? CurrentEvent { get; private set; }

    /// <summary>The event at whose start the player stands, or null.</summary>
    public StreetRaceEvent? OfferedEvent
    {
        get
        {
            if (Current != null || player.Body.LinearVelocity.Length() > StopSpeed)
            {
                return null;
            }

            foreach (var candidate in events)
            {
                if ((player.Body.Pose.Position - candidate.Start).Length() < StartDistance)
                {
                    return candidate;
                }
            }

            return null;
        }
    }

    /// <summary>Whether <see cref="Restart"/> is possible.</summary>
    public bool CanRestart => Current != null && IsStartFree(CurrentEvent!);

    /// <summary>Puts all cars to the start and begins the countdown. Allocates memory.</summary>
    /// <returns>False if the player is not at a start or somebody is in the way.</returns>
    public bool TryStart()
    {
        if (OfferedEvent is not { } offered || !IsStartFree(offered))
        {
            return false;
        }

        Start(offered);

        return true;
    }

    /// <summary>Puts all cars back to the start. Allocates memory.</summary>
    public void Restart() => Start(CurrentEvent!);

    /// <summary>Must be called before every step of the world.</summary>
    /// <returns>True if the player has just won.</returns>
    public bool Step()
    {
        var hasWon = false;

        if (Current != null)
        {
            hasWon = StepRace(Current);

            if (Current.Phase == StreetRacePhase.Countdown)
            {
                player.Input = Driver.Waiting;

                foreach (var opponent in opponents)
                {
                    opponent.Input = Driver.Waiting;
                }

                return false;
            }

            if (Current.Phase == StreetRacePhase.Finished && Current.PhaseTime > ResultTime)
            {
                Current = null;
            }
        }

        for (var i = 0; i < racers.Length; i++)
        {
            if (opponents[i].IsActive)
            {
                racers[i].Step();
            }
        }

        return hasWon;
    }

    private bool StepRace(StreetRace race)
    {
        var before = race.Phase;
        positions[0] = player.Body.Pose.Position;

        for (var i = 1; i < race.RacerCount; i++)
        {
            positions[i] = opponents[i - 1].Body.Pose.Position;
        }

        if (before == StreetRacePhase.Racing)
        {
            race.Drift?.Step(
                player.SlideAngle, player.Body.LinearVelocity.Length(), player.TryGetHardestContact(out _));
        }

        race.Step(positions.AsSpan(0, race.RacerCount));

        return before == StreetRacePhase.Racing && race is { Phase: StreetRacePhase.Finished, HasWon: true };
    }

    private void Start(StreetRaceEvent offered)
    {
        CurrentEvent = offered;
        Current = new StreetRace(offered.Plan, offered.Course, settings);
        var levels = offered.Plan.Opponents;
        racers = new StreetRacer[levels.Length];

        for (var i = 0; i < opponents.Length; i++)
        {
            if (i < levels.Length)
            {
                opponents[i].Reset(GetStartPose(offered, i), Vector3.Zero);
                racers[i] = new StreetRacer(
                    map, world, player, opponents[i], Current, racer: i + 1, levels[i], settings);
            }
            else
            {
                opponents[i].Deactivate();
            }
        }

        player.Reset(GetStartPose(offered, levels.Length), Vector3.Zero);
    }

    /// <param name="offered">The race.</param>
    /// <param name="slot">The opponents come first, the player is the last one.</param>
    private Pose GetStartPose(StreetRaceEvent offered, int slot)
    {
        var place = offered.Course.Gates[0].Place;
        var way = map.Ways[place.Way];
        var distance = way.GetSample(place.Sample).Distance - LineDistance - slot / 2 * RowDistance;
        var index = place.Sample;

        while (index > 0 && way.GetSample(index).Distance > distance)
        {
            index--;
        }

        var sample = way.GetSample(index);
        var pose = sample.GetPose(Vehicle.RecoveryHeight);
        var isAlone = offered.Plan.Opponents.Length == 0;
        var side = isAlone ? 0f : slot % 2 == 0 ? -1f : 1f;

        return pose with { Position = pose.Position + sample.Right * (side * sample.Width / 4f) };
    }

    private bool IsStartFree(StreetRaceEvent offered)
    {
        for (var i = 0; i <= offered.Plan.Opponents.Length; i++)
        {
            if (!IsFree(GetStartPose(offered, i).Position))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsFree(WorldPosition position)
    {
        foreach (var vehicle in world.Vehicles)
        {
            if (vehicle != player && !opponents.AsSpan().Contains(vehicle) && vehicle.IsActive &&
                (vehicle.Body.Pose.Position - position).Length() < FreeDistance)
            {
                return false;
            }
        }

        return true;
    }
}
