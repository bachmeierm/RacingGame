using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Crashes;

/// <summary>
/// What a car has suffered that the player can wreck. Only crashes that the player has a part in count, because
/// otherwise the others would wreck their cars without any help.
/// </summary>
/// <param name="vehicle">The car.</param>
/// <param name="player">The car of the player.</param>
/// <param name="settings">What the car withstands.</param>
internal sealed class RivalDamage(Vehicle vehicle, Vehicle player, RivalSettings settings)
{
    // For this time in seconds after a touch, the player is to blame for what the car hits.
    private const float BlameTime = 3f;

    // Whoever touches the side of the car and pushes it against a wall faster than this in m/s grinds it. That wrecks
    // it within this time in seconds.
    private const float MinGrindSpeed = 12f;
    private const float GrindTime = 1.6f;

    // The cars bounce a little while they push each other, in seconds.
    private const float MaxPushPause = 0.1f;

    // The body can also touch the ground.
    private const float MaxWallSlope = 0.5f;

    // One side of a car is everything within about 45° around its direction.
    private const float MinAlignment = 0.7f;

    // A wreck takes off and rolls over in the direction of the attack, in m/s and rad/s. It is much longer than wide, so
    // it turns slower over its front.
    private const float ThrowUpSpeed = 4.2f;
    private const float ThrowSpeed = 2.5f;
    private const float RollSpeed = 5.5f;
    private const float FlipSpeed = 2.4f;
    private const float TwistSpeed = 1.6f;

    private ImpactMeter impact;
    private Vector3 attackDirection;
    private Rollover rollover;
    private float timeSinceTouch = float.PositiveInfinity;
    private float timeSinceHeadOn = float.PositiveInfinity;

    /// <summary>From 0 for a new car to 1 for a wreck.</summary>
    public float Amount { get; private set; }

    public bool IsWrecked => Amount >= 1f;

    /// <summary>
    /// Whether the player is to blame for what happens to the car. Nobody wins a head-on crash, otherwise that would be
    /// the easiest way to wreck everybody.
    /// </summary>
    public bool IsBlamed => timeSinceTouch < BlameTime && !WasHeadOn;

    private bool WasHeadOn => timeSinceHeadOn < BlameTime;

    /// <summary>How the player has hit the car last.</summary>
    public TakedownKind Kind { get; private set; }

    /// <summary>Repairs the car.</summary>
    public void Reset()
    {
        Amount = 0f;
        impact.Reset(vehicle.Body.LinearVelocity);
        rollover = default;
        timeSinceTouch = float.PositiveInfinity;
        timeSinceHeadOn = float.PositiveInfinity;
        attackDirection = Vector3.Zero;
        Kind = TakedownKind.Simple;
    }

    /// <summary>Makes the car a wreck at once.</summary>
    public void Bury()
    {
        Amount = 1f;
        timeSinceTouch = 0f;
        timeSinceHeadOn = float.PositiveInfinity;
        Kind = TakedownKind.PursuitBreaker;
    }

    /// <summary>Must be called once in every step.</summary>
    /// <param name="takedowns">Knows the traffic that the player has pushed, or null without traffic.</param>
    public void Step(Takedowns? takedowns)
    {
        var body = vehicle.Body;
        var hasContact = vehicle.TryGetHardestContact(out _);
        var step = impact.Step(body.LinearVelocity, hasContact, verticalShare: 1f);
        timeSinceTouch += PhysicsWorld.TimeStep;
        timeSinceHeadOn += PhysicsWorld.TimeStep;

        if (vehicle.TryGetContact(player, out var contact))
        {
            timeSinceTouch = 0f;
            attackDirection = contact.Normal;
            Kind = GetKind(contact.Normal);

            // Pushing each other slowly is not a crash.
            if (IsFrontToFront(contact.Normal) && impact.Strength > settings.MinDamageKmh / 3.6f)
            {
                timeSinceHeadOn = 0f;
            }
        }
        else if (hasContact && takedowns?.IsHitByPushedTraffic(vehicle, BlameTime) == true)
        {
            timeSinceTouch = 0f;
            Kind = TakedownKind.TrafficCheck;
        }

        var canSuffer = IsBlamed || WasHeadOn;

        if (canSuffer && step > settings.MinDamageKmh / 3.6f)
        {
            Damage(step / (settings.WreckKmh / 3.6f));
        }

        // A roof does not carry a car.
        var limit = Kind == TakedownKind.Vertical ? settings.MinDamageKmh : settings.TakedownKmh;

        if (canSuffer && impact.Strength > limit / 3.6f)
        {
            Damage(1f);
        }

        if (timeSinceTouch < MaxPushPause && IsAtWall() &&
            body.LinearVelocity.Length() > MinGrindSpeed)
        {
            Damage(PhysicsWorld.TimeStep / GrindTime);
        }

        if (IsWrecked && IsBlamed && Kind != TakedownKind.Vertical)
        {
            Throw();
        }

        if (rollover.Step(body))
        {
            Amount = 1f;
        }
    }

    /// <summary>Shows everybody who has won.</summary>
    private void Throw()
    {
        var forward = Transform(-Vector3.UnitZ, vehicle);
        var direction = attackDirection with { Y = 0f };

        // The player may only have pushed somebody else.
        direction = direction.Length() > 0.1f ? Vector3.Normalize(direction) : Transform(Vector3.UnitX, vehicle);
        var speed = float.Lerp(RollSpeed, FlipSpeed, MathF.Abs(Vector3.Dot(direction, forward)));
        vehicle.Push(
            Vector3.UnitY * ThrowUpSpeed + direction * ThrowSpeed,
            Vector3.Cross(Vector3.UnitY, direction) * speed + (Vector3.UnitY + forward) * TwistSpeed);
    }

    private void Damage(float amount)
    {
        Amount = MathF.Min(Amount + amount, 1f);

        if (IsAtWall())
        {
            Kind = TakedownKind.Grinding;
        }
    }

    private bool IsAtWall() =>
        vehicle.TryGetWorldContact(out var contact) && MathF.Abs(contact.Normal.Y) < MaxWallSlope;

    /// <param name="normal">Points from the player to the car.</param>
    private bool IsFrontToFront(Vector3 normal) =>
        Vector3.Dot(normal, Transform(-Vector3.UnitZ, player)) > MinAlignment &&
        Vector3.Dot(normal, Transform(-Vector3.UnitZ, vehicle)) < -MinAlignment;

    /// <param name="normal">Points from the player to the car.</param>
    private TakedownKind GetKind(Vector3 normal)
    {
        if (normal.Y < -MinAlignment)
        {
            return TakedownKind.Vertical;
        }

        // Only an attack with the front of the player is a special one.
        if (Vector3.Dot(normal, Transform(-Vector3.UnitZ, player)) < MinAlignment)
        {
            return TakedownKind.Simple;
        }

        return MathF.Abs(Vector3.Dot(normal, Transform(Vector3.UnitX, vehicle))) > MinAlignment ? TakedownKind.TBone
            : Vector3.Dot(normal, Transform(-Vector3.UnitZ, vehicle)) > MinAlignment ? TakedownKind.Rear
            : TakedownKind.Simple;
    }

    private static Vector3 Transform(Vector3 direction, Vehicle car) =>
        Vector3.Transform(direction, car.Body.Pose.Orientation);
}
