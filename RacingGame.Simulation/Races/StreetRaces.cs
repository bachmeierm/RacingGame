using System.Numerics;
using RacingGame.Simulation.Crashes;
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

    // The drivers floor the pedal for this share of the time in seconds, and lift it for the rest. Each one starts a
    // little later than the one before.
    private const float RevTime = 1.3f;
    private const float RevShare = 0.65f;
    private const float RevDelay = 0.2f;

    // This long before the start in seconds, nobody lifts any more.
    private const float LaunchTime = 0.7f;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly Vehicle[] opponents;
    private readonly Vehicle firstOpponent;
    private readonly Vehicle? boss;
    private readonly StreetRaceEvent[] events;
    private readonly StreetRaceSettings settings;
    private readonly RivalSettings rivalSettings;
    private readonly WorldPosition[] positions = new WorldPosition[1 + MaxOpponentCount];
    private StreetRacer[] racers = [];

    /// <param name="map">The streets.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="opponents">The cars to race against. They are only in the world while they are needed.</param>
    /// <param name="events">All races.</param>
    /// <param name="settings">The rules.</param>
    /// <param name="rivalSettings">What the cars of the opponents withstand.</param>
    /// <param name="boss">
    /// The car of Mara, or null without her race. It takes the place of the first opponent and is always in the world.
    /// </param>
    public StreetRaces(
        RoadMap map,
        GameWorld world,
        Vehicle player,
        ReadOnlySpan<Vehicle> opponents,
        ReadOnlySpan<StreetRaceEvent> events,
        StreetRaceSettings settings,
        RivalSettings rivalSettings,
        Vehicle? boss = null)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(opponents.Length, MaxOpponentCount);
        this.map = map;
        this.world = world;
        this.player = player;
        this.settings = settings;
        this.rivalSettings = rivalSettings;
        this.opponents = opponents.ToArray();
        firstOpponent = opponents[0];
        this.boss = boss;
        this.events = events.ToArray();

        foreach (var opponent in opponents)
        {
            opponent.Deactivate();
        }
    }

    public ReadOnlySpan<StreetRaceEvent> Events => events;

    /// <summary>Counts the opponents that the player wrecks, or null if nobody does.</summary>
    public Takedowns? Takedowns { get; init; }

    /// <summary>Whether the race against Mara can start.</summary>
    public bool OffersBossRace { get; set; }

    /// <summary>Whether Mara drives a race or away from it. She is not where she usually waits.</summary>
    public bool IsBossDriving => opponents[0] == boss;

    /// <summary>The cars of the opponents. Only some of them are active.</summary>
    public ReadOnlySpan<Vehicle> Opponents => opponents;

    /// <param name="opponent">The index in <see cref="Opponents"/>.</param>
    /// <returns>From 0 for a new car to 1 for a wreck.</returns>
    public float GetDamage(int opponent) =>
        opponent < racers.Length && opponents[opponent].IsActive ? racers[opponent].Damage : 0f;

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
                if (IsOffered(candidate) &&
                    (player.Body.Pose.Position - candidate.Start).Length() < StartDistance)
                {
                    return candidate;
                }
            }

            return null;
        }
    }

    /// <summary>Whether <see cref="Restart"/> is possible.</summary>
    public bool CanRestart => Current != null && IsStartFree(CurrentEvent!);

    /// <summary>Whether the race can start now. Only the one against Mara is not always there.</summary>
    public bool IsOffered(StreetRaceEvent candidate) => !candidate.Plan.IsBossRace || OffersBossRace;

    /// <param name="slot">The place at the start. The opponents come first, the player is the last one.</param>
    public static bool IsLeftSlot(int slot) => slot % 2 == 0;

    /// <summary>Puts all cars to the start and begins the intro. Allocates memory.</summary>
    /// <returns>False if the player is not at a start or somebody is in the way.</returns>
    public bool TryStart()
    {
        if (OfferedEvent is not { } offered || !IsStartFree(offered))
        {
            return false;
        }

        Start(offered, hasIntro: true);

        return true;
    }

    /// <summary>Puts all cars back to the start and begins the countdown. Allocates memory.</summary>
    public void Restart() => Start(CurrentEvent!, hasIntro: false);

    /// <summary>Must be called before every step of the world.</summary>
    /// <returns>True if the player has just won.</returns>
    public bool Step()
    {
        var hasWon = false;

        if (Current != null)
        {
            hasWon = StepRace(Current);

            if (Current.IsWaiting)
            {
                Rev(Current);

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
                racers[i].Step(Takedowns);
            }
        }

        // Nobody has seen her any more, so she can wait somewhere else.
        if (Current == null && boss is { IsActive: false })
        {
            ReleaseBoss();
        }

        return hasWon;
    }

    /// <summary>Lets somebody else drive the car of Mara again.</summary>
    public void ReleaseBoss()
    {
        if (IsBossDriving)
        {
            opponents[0] = firstOpponent;
            firstOpponent.Deactivate();
        }
    }

    /// <summary>All cars spin their tires at the start. During the countdown, the player does that.</summary>
    private void Rev(StreetRace race)
    {
        for (var i = 0; i < opponents.Length; i++)
        {
            opponents[i].Input = GetBurnout(GetRevThrottle(race, i));
        }

        player.Input = GetBurnout(
            race.Phase == StreetRacePhase.Countdown ? player.Input.Throttle : GetRevThrottle(race, racers.Length));
    }

    private float GetRevThrottle(StreetRace race, int slot)
    {
        if (race.Phase == StreetRacePhase.Countdown && race.PhaseTime > settings.CountdownTime - LaunchTime)
        {
            return 1f;
        }

        var time = race.PhaseTime - slot * RevDelay;

        return time > 0f && time % RevTime < RevTime * RevShare ? 1f : 0f;
    }

    private static VehicleInput GetBurnout(float throttle) =>
        new(throttle, Brake: 0f, Steering: 0f, Burnout: true);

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

    private void Start(StreetRaceEvent offered, bool hasIntro)
    {
        CurrentEvent = offered;
        Current = new StreetRace(offered.Plan, offered.Course, settings, hasIntro);
        var levels = offered.Plan.Opponents;

        if (offered.Plan.IsBossRace)
        {
            opponents[0] = boss ?? throw new InvalidOperationException("Nobody drives this race.");
            firstOpponent.Deactivate();
        }
        else if (IsBossDriving)
        {
            opponents[0] = firstOpponent;
            boss!.Deactivate();
        }

        racers = new StreetRacer[levels.Length];

        for (var i = 0; i < opponents.Length; i++)
        {
            if (i < levels.Length)
            {
                opponents[i].Reset(GetStartPose(offered, i), Vector3.Zero);
                racers[i] = new StreetRacer(
                    map, world, player, opponents[i], Current, racer: i + 1, levels[i], settings, rivalSettings);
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
        var side = isAlone ? 0f : IsLeftSlot(slot) ? -1f : 1f;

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
            if (vehicle != player && vehicle != boss && !opponents.AsSpan().Contains(vehicle) && vehicle.IsActive &&
                (vehicle.Body.Pose.Position - position).Length() < FreeDistance)
            {
                return false;
            }
        }

        return true;
    }
}
