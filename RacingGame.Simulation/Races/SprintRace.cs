using System.Numerics;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Races;

/// <summary>
/// Lets the player race an opponent through the city, who uses the car that is otherwise in the canyon.
/// </summary>
public sealed class SprintRace : IWayChooser
{
    // How long the result is visible in seconds.
    private const float ResultTime = 5f;

    // The player starts a race when they stand within this distance from the start in meters.
    private const float StartDistance = 8f;
    private const float StopSpeed = 2f;

    // Nobody else may be this close to the starting places in meters.
    private const float FreeDistance = 7f;

    // The opponent turns as early as a pursuer, and looks far enough ahead to stop.
    private const float CornerCut = 10f;
    private const float LookAhead = 280f;

    // The lead in meters that has the full effect on the speed of the opponent.
    private const float FullRubberBandLead = 150f;

    // How fast the opponent leaves after the race in m/s, and when it is far enough away to vanish in meters.
    private const float LeavingSpeed = 25f;
    private const float VanishDistance = 120f;
    private const int StepsPerLook = 24;

    // An opponent who does not leave this radius in meters for this time in seconds is in a traffic jam. It goes on
    // this far ahead, where this much space is free, as long as the player cannot see it.
    private const float JamRadius = 10f;
    private const float MaxJamTime = 10f;
    private const float JamSkipDistance = 30f;
    private const float JamSpace = 12f;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly SprintSettings settings;
    private readonly RouteDriver opponent;
    private int stepsToLook;
    private MapPlace target;
    private WorldPosition jamPosition;
    private float jamTime;

    /// <param name="map">The streets.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="opponent">The car to race against.</param>
    /// <param name="course">Where to race.</param>
    /// <param name="settings">The rules.</param>
    public SprintRace(
        RoadMap map, GameWorld world, Vehicle player, Vehicle opponent, SprintCourse course, SprintSettings settings)
    {
        this.map = map;
        this.world = world;
        this.player = player;
        this.settings = settings;
        Course = course;
        this.opponent = new RouteDriver(
            map,
            opponent,
            new RouteStyle(
                RouteStyle.MiddleOfRoad,
                CornerCut,
                LookAhead,
                settings.GripUse,
                PassesBelowSpeed: float.PositiveInfinity),
            this);
    }

    public SprintCourse Course { get; }

    /// <summary>The current race, or null.</summary>
    public Sprint? Current { get; private set; }

    /// <summary>Whether the opponent is in the city. It leaves some time after the race.</summary>
    public bool UsesOpponent { get; private set; }

    /// <summary>Whether the player stands at the start.</summary>
    public bool IsAtStart =>
        Current == null && !UsesOpponent && player.Body.LinearVelocity.Length() < StopSpeed &&
        (player.Body.Pose.Position - Course.Gates[0].Pose.Position).Length() < StartDistance;

    int IWayChooser.ChooseNext(int way)
    {
        if (Course.TryGetNext(way, out var next))
        {
            return next;
        }

        // Behind the finish, or after a crash threw the car into another street.
        if (Current is { Phase: SprintPhase.Racing } && target.Way != way &&
            map.GetNext(way, target.Way) is var back && back != RoadMap.None)
        {
            return back;
        }

        foreach (var candidate in map.GetWaysAfter(way))
        {
            if (candidate != RoadMap.GetOpposite(way) && map.IsStreet(candidate) && !map.IsDeadEnd(candidate))
            {
                return candidate;
            }
        }

        return RoadMap.None;
    }

    /// <summary>Puts both cars next to each other and starts the countdown. Allocates memory.</summary>
    /// <returns>False if the player is not at the start or somebody is in the way.</returns>
    public bool TryStart()
    {
        if (!IsAtStart || !IsStartFree)
        {
            return false;
        }

        Start();

        return true;
    }

    /// <summary>Whether <see cref="Restart"/> is possible.</summary>
    public bool CanRestart => Current != null && IsStartFree;

    /// <summary>Puts both cars back to the start. Allocates memory.</summary>
    public void Restart() => Start();

    private bool IsStartFree => IsFree(GetStartPose(side: -1f).Position) && IsFree(GetStartPose(side: 1f).Position);

    private void Start()
    {
        Current = new Sprint(Course, settings);
        UsesOpponent = true;
        player.Reset(GetStartPose(side: 1f), Vector3.Zero);
        opponent.Vehicle.Reset(GetStartPose(side: -1f), Vector3.Zero);
        target = Course.Gates[1].Place;
        jamTime = 0f;
        opponent.Restart(Course.Gates[0].Place);
    }

    /// <summary>Must be called before every step of the world.</summary>
    /// <returns>True if the player has just won.</returns>
    public bool Step()
    {
        if (!UsesOpponent)
        {
            return false;
        }

        var hasWon = false;

        if (Current != null)
        {
            var before = Current.Phase;
            Current.Step(player.Body.Pose.Position, opponent.Vehicle.Body.Pose.Position);
            hasWon = before == SprintPhase.Racing && Current is { Phase: SprintPhase.Finished, HasWon: true };

            if (Current.Phase == SprintPhase.Countdown)
            {
                player.Input = Driver.Waiting;
                opponent.Vehicle.Input = Driver.Waiting;
                return false;
            }

            if (Current.Phase == SprintPhase.Finished && Current.PhaseTime > ResultTime)
            {
                Current = null;
            }
        }

        if (opponent.IsLost)
        {
            // The player can get back on the road at any time, too.
            var place = opponent.FindPlace();
            Place(place);
        }

        if (stepsToLook-- <= 0)
        {
            stepsToLook = StepsPerLook - 1;
            Look();
        }

        opponent.Update(world.Vehicles, GetOpponentSpeed());

        return hasWon;
    }

    private void Look()
    {
        var position = opponent.Vehicle.Body.Pose.Position;

        if (Current is { Phase: SprintPhase.Racing } race)
        {
            // Leads an opponent who has missed a turn or a gate back to it.
            target = Course.Gates[race.OpponentGate].Place;
            opponent.TurnAroundFor(ref target);
            LeaveJam(position);
        }
        else if (Current == null)
        {
            UsesOpponent = (position - player.Body.Pose.Position).Length() < VanishDistance ||
                           Visibility.CanSee(world, player.Body.Pose.Position, position);
        }
    }

    private void LeaveJam(WorldPosition position)
    {
        jamTime += StepsPerLook * PhysicsWorld.TimeStep;

        if ((position - jamPosition).Length() > JamRadius)
        {
            jamPosition = position;
            jamTime = 0f;
        }

        var playerPosition = player.Body.Pose.Position;

        if (jamTime > MaxJamTime &&
            !Visibility.CanSee(world, playerPosition, position) &&
            opponent.TryFindFreePlace(world.Vehicles, JamSkipDistance, JamSpace, out var place) &&
            !Visibility.CanSee(world, playerPosition, opponent.GetPose(place).Position))
        {
            Place(place);
        }
    }

    private void Place(MapPlace place)
    {
        opponent.Vehicle.Reset(opponent.GetPose(place), Vector3.Zero);
        opponent.Restart(place);
    }

    private float GetOpponentSpeed()
    {
        if (Current is not { Phase: SprintPhase.Racing } race)
        {
            return LeavingSpeed;
        }

        var ahead = Math.Clamp(-race.Lead / FullRubberBandLead, 0f, 1f);

        return settings.MaxSpeedKmh / 3.6f * (1f - settings.RubberBand * ahead);
    }

    /// <param name="side">-1 for the left half of the street, 1 for the right one.</param>
    private Pose GetStartPose(float side)
    {
        var place = Course.Gates[0].Place;
        var sample = map.Ways[place.Way].GetSample(place.Sample);
        var pose = sample.GetPose(Vehicle.RecoveryHeight);

        return pose with { Position = pose.Position + sample.Right * (side * sample.Width / 4f) };
    }

    private bool IsFree(WorldPosition position)
    {
        foreach (var vehicle in world.Vehicles)
        {
            if (vehicle != player && vehicle != opponent.Vehicle && vehicle.IsActive &&
                (vehicle.Body.Pose.Position - position).Length() < FreeDistance)
            {
                return false;
            }
        }

        return true;
    }
}
