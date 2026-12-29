using System.Numerics;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Police;

/// <summary>A police car that drives through the city like a civilian, until it sees the player offend.</summary>
public sealed class PolicePatrol
{
    // How long the end of a pursuit is worth a message, in seconds.
    private const float ResultTime = 3f;

    // Looking for walls takes time, and nobody reacts faster.
    private const int StepsPerLook = 24;
    private const int TriesPerLook = 60;

    // Officers see what is ahead of them, and hear what is closer than this in meters.
    private const float HearingDistance = 20f;
    private const float EyeHeight = 1.2f;

    // The centers of two cars that touch each other are closer than this in meters.
    private const float TouchDistance = 6f;

    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly PoliceSettings settings;
    private readonly HiddenPlaces places;
    private readonly Civilian calmDriver;
    private readonly PursuitDriver pursuitDriver;
    private float timeSinceResult = float.PositiveInfinity;
    private int stepsToLook;
    private bool isSeen;
    private bool hasRammed;

    /// <param name="map">The streets and the canyon.</param>
    /// <param name="world">The world with all cars.</param>
    /// <param name="player">The car to watch.</param>
    /// <param name="vehicle">The police car.</param>
    /// <param name="traffic">The traffic in which the police car drives.</param>
    /// <param name="trafficSettings">How the police car drives on patrol.</param>
    /// <param name="settings">How the police hunts.</param>
    /// <param name="seed">The same number gives the same patrol.</param>
    public PolicePatrol(
        RoadMap map,
        GameWorld world,
        Vehicle player,
        Vehicle vehicle,
        CityTraffic traffic,
        TrafficSettings trafficSettings,
        PoliceSettings settings,
        int seed)
    {
        this.world = world;
        this.player = player;
        this.settings = settings;
        var random = new Random(seed);
        places = new HiddenPlaces(map, world, random);
        Pursuit = new Pursuit(settings);
        calmDriver = new Civilian(
            trafficSettings.CarCount, vehicle, map, traffic.Claims, trafficSettings, random);
        pursuitDriver = new PursuitDriver(map, vehicle, settings, random);
        calmDriver.Vanish();
    }

    public Pursuit Pursuit { get; }

    /// <summary>How long the current pursuit has been going on in seconds, or 0 without one.</summary>
    public float PursuitTime { get; private set; }

    /// <summary>How the last pursuit ended.</summary>
    public PursuitEvent LastResult { get; private set; }

    /// <summary>Whether a pursuit has just ended with a result.</summary>
    public bool HasNewResult => timeSinceResult < ResultTime;

    public Vehicle Vehicle => calmDriver.Vehicle;

    /// <summary>Lets the police act. Must be called before the step of the world.</summary>
    /// <param name="isOnDuty">False while the police ignores the player.</param>
    public PursuitEvent Step(bool isOnDuty)
    {
        hasRammed |= IsRamming();
        timeSinceResult += PhysicsWorld.TimeStep;

        if (stepsToLook-- == 0)
        {
            stepsToLook = StepsPerLook - 1;
            isSeen = isOnDuty && Vehicle.IsActive && Sees();

            if (Pursuit.State == PursuitState.None)
            {
                Reposition();
            }
        }

        if (!isOnDuty)
        {
            isSeen = false;

            if (Pursuit.State != PursuitState.None)
            {
                Pursuit.End();
                PursuitTime = 0f;
                calmDriver.Resume();
            }
        }

        if (!Vehicle.IsActive)
        {
            hasRammed = false;
            return PursuitEvent.None;
        }

        var body = player.Body;
        var speed = body.LinearVelocity.Length();
        var result = Pursuit.Step(new PoliceObservation(
            isSeen,
            hasRammed || speed > settings.SpeedingKmh / 3.6f,
            (body.Pose.Position - Vehicle.Body.Pose.Position).Length(),
            speed,
            body.Pose.Position));

        // The next look decides whether somebody has seen it.
        hasRammed &= stepsToLook > 0;

        if (result == PursuitEvent.Started)
        {
            calmDriver.Pause();
            pursuitDriver.Start(body.Pose.Position, body.LinearVelocity);
        }
        else if (result != PursuitEvent.None)
        {
            LastResult = result;
            timeSinceResult = 0f;
            calmDriver.Resume();
        }

        if (Pursuit.State == PursuitState.None)
        {
            PursuitTime = 0f;
            Vehicle.EnginePower = 1f;
            calmDriver.Step(world.Vehicles);
        }
        else
        {
            PursuitTime += PhysicsWorld.TimeStep;
            Vehicle.EnginePower = settings.EnginePower;
            pursuitDriver.Step(world.Vehicles, player, Pursuit, isSeen);
        }

        return result;
    }

    private bool Sees()
    {
        var pose = Vehicle.Body.Pose;
        var eye = pose.Position + Vector3.UnitY * EyeHeight;
        var offset = player.Body.Pose.Position + Vector3.UnitY * EyeHeight - eye;
        var distance = offset.Length();

        if (distance < HearingDistance)
        {
            return true;
        }

        return distance < settings.SightDistance &&
               Vector3.Dot(offset, Vector3.Transform(-Vector3.UnitZ, pose.Orientation)) > 0f &&
               !world.TryCastRay(eye, offset / distance, distance, out _);
    }

    /// <returns>True if the player and another car next to it have been hit hard in the last step.</returns>
    private bool IsRamming()
    {
        if (!IsHit(player))
        {
            return false;
        }

        foreach (var vehicle in world.Vehicles)
        {
            var offset = vehicle.Body.Pose.Position - player.Body.Pose.Position;

            if (vehicle != player && vehicle.IsActive && offset.Length() < TouchDistance && IsHit(vehicle))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsHit(Vehicle vehicle) =>
        vehicle.TryGetHardestContact(out var contact) &&
        contact.Impulse / vehicle.Settings.Mass > settings.RammingKmh / 3.6f;

    /// <summary>Lets a patrol that is far away or stuck appear on another street.</summary>
    private void Reposition()
    {
        var position = player.Body.Pose.Position;

        if (!Vehicle.IsActive)
        {
            var distances = (settings.MinDistance, settings.MaxDistance);

            if (places.TryFind(calmDriver.Driver, position, distances, TriesPerLook, canBeSeen: false, out var place))
            {
                calmDriver.Appear(place);
            }

            return;
        }

        var own = Vehicle.Body.Pose.Position;
        var isFar = (own - position).Length() > settings.MaxDistance;

        if ((isFar || calmDriver.IsLost || calmDriver.WaitTime > CityTraffic.MaxWaitTime) &&
            !Visibility.CanSee(world, position, own))
        {
            calmDriver.Vanish();
        }
    }
}
