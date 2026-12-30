using System.Numerics;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Drivers;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Races;

/// <summary>Drives a car through all gates of a race, and out of sight afterwards.</summary>
internal sealed class StreetRacer : IWayChooser
{
    // Turns as early as a pursuer, and looks far enough ahead to stop.
    private const float CornerCut = 10f;
    private const float LookAhead = 280f;

    // The lead in meters that has the full effect on the speed.
    private const float FullRubberBandLead = 150f;

    // How fast the car leaves after the race in m/s, and when it is far enough away to vanish in meters.
    private const float LeavingSpeed = 25f;
    private const float VanishDistance = 120f;
    private const int StepsPerLook = 24;

    // A car that does not leave this radius in meters for this time in seconds is in a traffic jam. It goes on this
    // far ahead, where this much space is free, as long as the player cannot see it.
    private const float JamRadius = 10f;
    private const float MaxJamTime = 10f;
    private const float JamSkipDistance = 30f;
    private const float JamSpace = 12f;

    private readonly RoadMap map;
    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly StreetRace race;
    private readonly StreetRaceSettings settings;
    private readonly RouteDriver driver;
    private readonly RivalDamage damage;
    private readonly float wreckTime;
    private readonly int racer;
    private readonly float maxSpeed;
    private int stepsToLook;
    private MapPlace target;
    private WorldPosition jamPosition;
    private float jamTime;
    private float wreckedTime;

    /// <param name="map">The streets.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="vehicle">The car to drive, which already stands at the start.</param>
    /// <param name="race">Where to race.</param>
    /// <param name="racer">The number of the car in the race.</param>
    /// <param name="level">How good the driver is.</param>
    /// <param name="settings">What the level means.</param>
    /// <param name="rivalSettings">What the car withstands.</param>
    public StreetRacer(
        RoadMap map,
        GameWorld world,
        Vehicle player,
        Vehicle vehicle,
        StreetRace race,
        int racer,
        int level,
        StreetRaceSettings settings,
        RivalSettings rivalSettings)
    {
        this.map = map;
        this.world = world;
        this.player = player;
        this.race = race;
        this.racer = racer;
        this.settings = settings;
        maxSpeed = settings.GetMaxSpeed(level);
        target = race.Course.Gates[1].Place;

        // The cars look at different times, which spreads the work.
        stepsToLook = racer * StepsPerLook / (StreetRaces.MaxOpponentCount + 1);
        var style = new RouteStyle(
            RouteStyle.MiddleOfRoad,
            CornerCut,
            LookAhead,
            settings.GetGripUse(level),
            PassesBelowSpeed: float.PositiveInfinity);
        driver = new RouteDriver(map, vehicle, style, this, phase: racer);
        driver.Restart(driver.FindPlace());
        damage = new RivalDamage(vehicle, player, rivalSettings);
        damage.Reset();
        wreckTime = rivalSettings.RaceWreckTime;
    }

    /// <summary>From 0 for a new car to 1 for a wreck.</summary>
    public float Damage => damage.Amount;

    private Vehicle Vehicle => driver.Vehicle;

    int IWayChooser.ChooseNext(int way)
    {
        if (race.Course.TryGetNext(way, out var next))
        {
            return next;
        }

        // After a crash threw the car into another street.
        if (race.Phase == StreetRacePhase.Racing && target.Way != way &&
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

    /// <summary>Must be called before every step of the world, except during the countdown.</summary>
    /// <param name="takedowns">Receives a wreck that is the fault of the player, or null if nobody counts.</param>
    public void Step(Takedowns? takedowns)
    {
        if (damage.IsWrecked)
        {
            WaitForRepair();
            return;
        }

        damage.Step(takedowns);

        if (damage.IsWrecked)
        {
            wreckedTime = 0f;
            Vehicle.Input = Driver.Waiting;
            world.BreakPartsOff(Vehicle);

            if (damage.IsBlamed)
            {
                takedowns?.Add(damage.Kind, Vehicle);
            }

            return;
        }

        if (driver.IsLost)
        {
            // The player can get back on the road at any time, too.
            Place(driver.FindPlace());
        }

        if (stepsToLook-- <= 0)
        {
            stepsToLook = StepsPerLook - 1;

            if (!Look())
            {
                Vehicle.Input = Driver.Waiting;
                Vehicle.Deactivate();
                return;
            }
        }

        driver.Update(world.Vehicles, GetSpeed());
    }

    /// <summary>A wreck only costs time, because a race is not won by ramming everybody.</summary>
    private void WaitForRepair()
    {
        wreckedTime += PhysicsWorld.TimeStep;

        if (wreckedTime < wreckTime)
        {
            return;
        }

        Place(driver.TryFindFreePlace(world.Vehicles, minDistance: 0f, JamSpace, out var free)
            ? free
            : driver.FindPlace());
        damage.Reset();
    }

    /// <returns>False if the car is not needed any more and nobody sees it.</returns>
    private bool Look()
    {
        var position = Vehicle.Body.Pose.Position;

        if (race.Phase == StreetRacePhase.Racing)
        {
            // Leads a driver who has missed a turn or a gate back to it.
            target = race.Course.Gates[race.GetNextGate(racer)].Place;
            driver.TurnAroundFor(ref target);
            LeaveJam(position);
            return true;
        }

        return (position - player.Body.Pose.Position).Length() < VanishDistance ||
               Visibility.CanSee(world, player.Body.Pose.Position, position);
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
            driver.TryFindFreePlace(world.Vehicles, JamSkipDistance, JamSpace, out var place) &&
            !Visibility.CanSee(world, playerPosition, driver.GetPose(place).Position))
        {
            Place(place);
        }
    }

    private void Place(MapPlace place)
    {
        Vehicle.Reset(driver.GetPose(place), Vector3.Zero);
        driver.Restart(place);
    }

    private float GetSpeed()
    {
        if (race.Phase != StreetRacePhase.Racing)
        {
            return LeavingSpeed;
        }

        var ahead = Math.Clamp(race.GetLead(racer) / FullRubberBandLead, 0f, 1f);

        return maxSpeed * (1f - settings.RubberBand * ahead);
    }
}
