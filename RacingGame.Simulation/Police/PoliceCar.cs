using System.Numerics;
using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Navigation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Police;

/// <summary>A police car. It drives like a civilian until it hunts the player.</summary>
public sealed class PoliceCar
{
    // Officers see what is ahead of them, and hear what is closer than this in meters.
    private const float HearingDistance = 20f;
    private const float EyeHeight = 1.2f;

    private static readonly VehicleInput Parked = new(0f, 0f, 0f, Handbrake: true);

    private readonly GameWorld world;
    private readonly Vehicle player;
    private readonly PoliceSettings settings;
    private readonly Civilian calmDriver;
    private readonly PursuitDriver pursuitDriver;
    private readonly RivalDamage damage;

    internal PoliceCar(
        GameWorld world,
        Vehicle player,
        PoliceSettings settings,
        RivalSettings rivalSettings,
        Civilian calmDriver,
        PursuitDriver pursuitDriver,
        bool isSuv)
    {
        this.world = world;
        this.player = player;
        this.settings = settings;
        this.calmDriver = calmDriver;
        this.pursuitDriver = pursuitDriver;
        damage = new RivalDamage(calmDriver.Vehicle, player, rivalSettings);
        IsSuv = isSuv;
        calmDriver.Vanish();
    }

    public Vehicle Vehicle => calmDriver.Vehicle;

    /// <summary>Whether this is one of the heavy cars for the last heat level.</summary>
    public bool IsSuv { get; }

    /// <summary>How long the car has been hunting the player in seconds, or 0 if it is not.</summary>
    public float HuntingTime { get; private set; }

    public bool IsHunting => HuntingTime > 0f;

    /// <summary>Whether the car stands in a road block.</summary>
    public bool IsBlocking { get; private set; }

    /// <summary>How long the beacons have been on in seconds, or 0 while they are off.</summary>
    public float AlarmTime { get; private set; }

    /// <summary>From 0 for a new car to 1 for a wreck.</summary>
    public float Damage => damage.Amount;

    /// <summary>Whether the car is broken. It rolls to a stop and stays until nobody sees it.</summary>
    public bool IsWrecked => damage.IsWrecked;

    /// <summary>Whether the officers saw the player when they looked last.</summary>
    internal bool IsSeeing { get; private set; }

    internal float DistanceToPlayer => (player.Body.Pose.Position - Vehicle.Body.Pose.Position).Length();

    /// <summary>Whether the officers could get out and arrest the player.</summary>
    internal bool IsInReach => DistanceToPlayer < settings.CaughtDistance && IsOnLevelOfPlayer;

    private bool IsOnLevelOfPlayer => RoadLevel.IsSame(player.Body.Pose.Position, Vehicle.Body.Pose.Position);

    /// <summary>Whether the car cannot drive on, for example because it lies on its roof.</summary>
    internal bool IsStranded => calmDriver.IsLost || calmDriver.WaitTime > CityTraffic.MaxWaitTime;

    internal RouteDriver Driver => calmDriver.Driver;

    internal void Look(bool isOnDuty)
    {
        IsSeeing = isOnDuty && Vehicle.IsActive && !IsWrecked && Sees();
    }

    internal void Appear(MapPlace place)
    {
        calmDriver.Appear(place);
        damage.Reset();
    }

    /// <summary>Stands still at a place until <see cref="Vanish"/>.</summary>
    internal void Block(in Pose pose)
    {
        Vehicle.Reset(pose, Vector3.Zero);
        Vehicle.Input = Parked;
        damage.Reset();
        IsBlocking = true;
    }

    /// <summary>Must be called once in every step while the car is active.</summary>
    /// <param name="takedowns">Receives a wreck that is the fault of the player, or null if nobody counts.</param>
    /// <param name="isBuried">Whether a pursuit breaker falls on the car.</param>
    /// <returns>True if the car has just become a wreck.</returns>
    internal bool TakeDamage(Takedowns? takedowns, bool isBuried)
    {
        if (IsWrecked)
        {
            return false;
        }

        damage.Step(takedowns);

        if (isBuried)
        {
            damage.Bury();
        }

        if (!IsWrecked)
        {
            return false;
        }

        calmDriver.Pause();
        Vehicle.EnginePower = 1f;
        Vehicle.Input = Parked;
        HuntingTime = 0f;
        IsBlocking = false;
        IsSeeing = false;

        if (damage.IsBlamed)
        {
            takedowns?.Add(damage.Kind, Vehicle);
        }

        return true;
    }

    internal void Vanish()
    {
        calmDriver.Vanish();
        HuntingTime = 0f;
        AlarmTime = 0f;
        IsBlocking = false;
        IsSeeing = false;
    }

    internal void StartHunting(Pursuit pursuit)
    {
        calmDriver.Pause();
        pursuitDriver.Start(pursuit.LastKnownPosition, player.Body.LinearVelocity);
        Vehicle.EnginePower = settings.EnginePower;
        HuntingTime = PhysicsWorld.TimeStep;
    }

    internal void StopHunting()
    {
        calmDriver.Resume();
        Vehicle.EnginePower = 1f;
        HuntingTime = 0f;
    }

    /// <summary>Sets the input of the car for the next step.</summary>
    /// <param name="pursuit">What the police knows.</param>
    /// <param name="place">The place around the player that the car takes.</param>
    /// <param name="canRam">Whether the car may hit the player on purpose.</param>
    internal void Step(Pursuit pursuit, PursuitPlace place, bool canRam)
    {
        AlarmTime = IsHunting || IsBlocking ? AlarmTime + PhysicsWorld.TimeStep : 0f;

        if (IsWrecked || IsBlocking)
        {
            return;
        }

        if (!IsHunting)
        {
            calmDriver.Step(world.Vehicles);
            return;
        }

        HuntingTime += PhysicsWorld.TimeStep;
        pursuitDriver.Step(world.Vehicles, player, pursuit, new PursuitOrder(IsSeeing, place, canRam));
    }

    private bool Sees()
    {
        var pose = Vehicle.Body.Pose;
        var eye = pose.Position + Vector3.UnitY * EyeHeight;
        var offset = player.Body.Pose.Position + Vector3.UnitY * EyeHeight - eye;
        var distance = offset.Length();

        if (distance < HearingDistance && IsOnLevelOfPlayer)
        {
            return true;
        }

        return distance < settings.SightDistance &&
               Vector3.Dot(offset, Vector3.Transform(-Vector3.UnitZ, pose.Orientation)) > 0f &&
               !world.TryCastRay(eye, offset / distance, distance, out _);
    }
}
