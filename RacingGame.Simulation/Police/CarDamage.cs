using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Police;

/// <summary>
/// What a police car has suffered. Only crashes that the player has a part in count, because otherwise the police would
/// wreck its cars without any help.
/// </summary>
/// <param name="settings">What a car withstands.</param>
internal sealed class CarDamage(PoliceSettings settings)
{
    // For this time in seconds after a touch, the player is to blame for what the car hits.
    private const float BlameTime = 3f;

    // A car whose roof points down like this for this time in seconds does not get up again.
    private const float MinUpright = 0.3f;
    private const float RolledOverTime = 2f;

    private Vector3 previousVelocity;
    private float timeSinceTouch = float.PositiveInfinity;
    private float rolledOverTime;

    /// <summary>From 0 for a new car to 1 for a wreck.</summary>
    public float Amount { get; private set; }

    public bool IsWrecked => Amount >= 1f;

    /// <summary>Repairs the car.</summary>
    public void Reset(Vehicle vehicle)
    {
        Amount = 0f;
        previousVelocity = vehicle.Body.LinearVelocity;
        timeSinceTouch = float.PositiveInfinity;
        rolledOverTime = 0f;
    }

    /// <summary>Makes the car a wreck at once.</summary>
    public void Destroy() => Amount = 1f;

    /// <summary>Must be called once in every step.</summary>
    /// <param name="vehicle">The car.</param>
    /// <param name="isTouched">Whether the player touched it in the last step.</param>
    public void Step(Vehicle vehicle, bool isTouched)
    {
        var body = vehicle.Body;
        var impact = (body.LinearVelocity - previousVelocity).Length();
        previousVelocity = body.LinearVelocity;
        timeSinceTouch = isTouched ? 0f : timeSinceTouch + PhysicsWorld.TimeStep;

        if (timeSinceTouch < BlameTime && impact > settings.MinDamageKmh / 3.6f)
        {
            Amount = MathF.Min(Amount + impact / (settings.WreckKmh / 3.6f), 1f);
        }

        var isUpright = Vector3.Transform(Vector3.UnitY, body.Pose.Orientation).Y > MinUpright;
        rolledOverTime = isUpright ? 0f : rolledOverTime + PhysicsWorld.TimeStep;

        if (rolledOverTime > RolledOverTime)
        {
            Amount = 1f;
        }
    }
}
