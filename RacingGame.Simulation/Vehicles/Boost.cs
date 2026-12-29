using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>The stored boost. Risky driving fills it.</summary>
internal sealed class Boost
{
    // Drifts with this angle or more fill the boost at the full rate.
    private const float FullDriftAngle = 30f * MathF.PI / 180f;

    private bool isExhausted;

    /// <summary>From 0 to 1.</summary>
    public float Amount { get; private set; }

    public bool IsActive { get; private set; }

    public void Add(float amount) => Amount = Math.Clamp(Amount + amount, 0f, 1f);

    /// <param name="settings">The settings of the vehicle.</param>
    /// <param name="isRequested">True while the driver holds the button.</param>
    /// <param name="driftAngle">The angle of the current drift in radians, 0 without one.</param>
    /// <param name="speed">The speed in m/s, 0 in the air.</param>
    public void Update(VehicleSettings settings, bool isRequested, float driftAngle, float speed)
    {
        // An empty boost needs a new press of the button, otherwise it would flicker while it refills.
        isExhausted &= isRequested;
        IsActive = isRequested && !isExhausted && Amount > 0f;

        if (IsActive)
        {
            Amount = MathF.Max(Amount - PhysicsWorld.TimeStep / settings.BoostDuration, 0f);
            isExhausted = Amount == 0f;
            return;
        }

        var driftShare = MathF.Min(MathF.Abs(driftAngle) / FullDriftAngle, 1f);
        var rate = settings.BoostFromDrift * driftShare;

        if (speed * 3.6f > settings.BoostFromSpeedStartKmh)
        {
            rate += settings.BoostFromSpeed;
        }

        Amount = MathF.Min(Amount + rate * PhysicsWorld.TimeStep, 1f);
    }
}
