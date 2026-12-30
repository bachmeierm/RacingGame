using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Crashes;

/// <summary>
/// Takes the car away from the player after a hard impact and adds up the damage. The damage is only visible, it does
/// not change how the car drives.
/// </summary>
public sealed class PlayerCrash
{
    // An impact takes several steps. Its parts add up as long as they follow each other within about this time in
    // seconds. Scraping along a wall never adds up to a crash.
    private const float ImpactTime = 0.08f;

    // The suspension is made for hard landings.
    private const float VerticalShare = 0.5f;

    // Who moves further than this in a step in addition to their speed was put somewhere else, in meters.
    private const float MaxJump = 0.5f;

    // The front of a car is everything within about 45° around its direction.
    private const float MinFrontAlignment = 0.7f;

    // The car takes off a little and turns over its front, in m/s and rad/s.
    private const float LaunchSpeed = 2.6f;
    private const float LaunchSpin = 2.2f;

    private readonly GameWorld world;
    private readonly Vehicle player;
    private WorldPosition previousPosition;
    private Vector3 previousVelocity;
    private Vector3 impact;
    private Rollover rollover;
    private float immuneTime;

    /// <param name="world">The world after whose steps this is called.</param>
    /// <param name="player">The car of the player.</param>
    /// <param name="settings">When it crashes.</param>
    public PlayerCrash(GameWorld world, Vehicle player, CrashSettings settings)
    {
        this.world = world;
        this.player = player;
        Settings = settings;
        Remember();
    }

    /// <summary>Can be replaced at any time.</summary>
    public CrashSettings Settings { get; set; }

    /// <summary>From 0 for a new car to 1 for a wreck.</summary>
    public float Damage { get; private set; }

    /// <summary>Whether only the workshop can help.</summary>
    public bool IsWrecked => Damage >= 1f;

    /// <summary>Whether the car has crashed and the player does not control it.</summary>
    public bool IsActive { get; private set; }

    /// <summary>The time since the start of the current crash in seconds.</summary>
    public float Time { get; private set; }

    /// <summary>The number of crashes so far.</summary>
    public int Count { get; private set; }

    /// <summary>Where the last crash began.</summary>
    public WorldPosition Position { get; private set; }

    /// <summary>Where the car was going before the last crash. A unit vector, or zero if it stood.</summary>
    public Vector3 Direction { get; private set; }

    /// <summary>Takes the controls away during a crash. Must be called before every step of the world.</summary>
    public void Control()
    {
        if (IsActive)
        {
            player.Input = default;
        }
    }

    /// <summary>Must be called after every step of the world.</summary>
    /// <returns>True if a crash is over. Somebody has to put the car back on the road or replace the wreck.</returns>
    public bool Step()
    {
        var body = player.Body;
        var velocity = body.LinearVelocity;
        var reach = (previousVelocity.Length() + velocity.Length()) * PhysicsWorld.TimeStep + MaxJump;
        var wasMoved = (body.Pose.Position - previousPosition).Length() > reach;

        if (wasMoved)
        {
            IsActive = false;
            Remember();
            return false;
        }

        if (IsActive)
        {
            Remember();
            Time += PhysicsWorld.TimeStep;
            return Time >= Settings.CrashTime;
        }

        immuneTime -= PhysicsWorld.TimeStep;
        impact *= 1f - PhysicsWorld.TimeStep / ImpactTime;
        var hasContact = player.TryGetHardestContact(out var contact);

        if (hasContact)
        {
            impact += (velocity - previousVelocity) * new Vector3(1f, VerticalShare, 1f);
        }

        var strength = hasContact && IsAttacking(contact) ? Settings.AttackerStrength : 1f;
        var isOverturned = rollover.Step(body);

        if (immuneTime <= 0f && (isOverturned || impact.Length() * 3.6f > Settings.CrashKmh * strength))
        {
            Start(impact.Length() * 3.6f, contact.Normal);
        }

        Remember();

        return false;
    }

    /// <summary>Ends a crash with the next step.</summary>
    public void Skip() => Time = Settings.CrashTime;

    /// <summary>Must be called when the player has the car back.</summary>
    public void End()
    {
        IsActive = false;
        immuneTime = Settings.ImmuneTime;
        Remember();
    }

    /// <summary>Makes the car new.</summary>
    public void Repair() => Damage = 0f;

    private void Start(float impactKmh, Vector3 normal)
    {
        IsActive = true;
        Time = 0f;
        Count++;
        Position = player.Body.Pose.Position;
        Direction = previousVelocity.Length() > 1f ? Vector3.Normalize(previousVelocity) : Vector3.Zero;
        Damage = MathF.Min(Damage + Settings.Damage + impactKmh / 100f * Settings.DamagePer100Kmh, 1f);

        var ahead = -normal with { Y = 0f };

        if (ahead.Length() > 0.5f)
        {
            player.Push(
                Vector3.UnitY * LaunchSpeed,
                Vector3.Cross(Vector3.UnitY, Vector3.Normalize(ahead)) * LaunchSpin);
        }

        if (IsWrecked)
        {
            world.BreakPartsOff(player);
        }
    }

    /// <returns>True if the player hits another car with their front, but not its front.</returns>
    private bool IsAttacking(in SurfaceContact contact)
    {
        if (contact.OtherBody < 0 || contact.OtherBody >= world.Vehicles.Length)
        {
            return false;
        }

        var other = world.Vehicles[contact.OtherBody].Body.Pose.Orientation;

        return Vector3.Dot(-contact.Normal, GetForward(player.Body.Pose.Orientation)) > MinFrontAlignment &&
               Vector3.Dot(contact.Normal, GetForward(other)) < MinFrontAlignment;
    }

    private static Vector3 GetForward(Quaternion orientation) => Vector3.Transform(-Vector3.UnitZ, orientation);

    private void Remember()
    {
        previousPosition = player.Body.Pose.Position;
        previousVelocity = player.Body.LinearVelocity;

        if (IsActive || immuneTime > 0f)
        {
            impact = Vector3.Zero;
            rollover = default;
        }
    }
}
