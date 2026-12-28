using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>
/// Decides when a vehicle drifts and which angle the driver wants. The throttle keeps the drift, steering into the
/// curve widens the angle and steering against it ends the drift.
/// </summary>
/// <remarks>
/// The slide angle is the angle from the movement to the direction of the vehicle, positive if it points to the left of
/// its movement, as in a left curve.
/// </remarks>
internal sealed class Drift
{
    private const float MinStartSpeed = 8f;
    private const float MinSpeed = 5f;

    // A slide of this angle becomes a drift without the handbrake.
    private const float StartAngle = 15f * MathF.PI / 180f;
    private const float EndAngle = 4f * MathF.PI / 180f;

    private const float MinStartSteering = 0.2f;

    // The share of the full angle without steering.
    private const float NeutralShare = 0.75f;

    // How quickly the front wheels change between the driver and the drift, in 1/s.
    private const float BlendRate = 5f;

    /// <summary>1 in a left curve, -1 in a right curve.</summary>
    private float direction;

    public bool IsActive { get; private set; }

    /// <summary>The desired slide angle in radians.</summary>
    public float TargetAngle { get; private set; }

    /// <summary>The share of the front wheel angle that the drift controls, from 0 to 1.</summary>
    public float SteeringShare { get; private set; }

    public void Reset()
    {
        IsActive = false;
        TargetAngle = 0f;
        SteeringShare = 0f;
    }

    public void Update(VehicleSettings settings, in VehicleInput input, float slideAngle, float forwardSpeed)
    {
        var slidesToOtherSide = slideAngle * direction < -StartAngle;

        if (!IsActive || slidesToOtherSide)
        {
            TryStart(input, slideAngle, forwardSpeed);
        }

        if (IsActive)
        {
            var throttle = input.Handbrake ? 1f : Math.Clamp(input.Throttle - input.Brake, 0f, 1f);
            var steering = Math.Clamp(NeutralShare * (1f + GetInwardSteering(input.Steering)), 0f, 1f);
            TargetAngle = direction * float.DegreesToRadians(settings.DriftAngleDegrees) * throttle * steering;

            var isStraight = MathF.Abs(slideAngle) < EndAngle && MathF.Abs(TargetAngle) < EndAngle;

            // The speed also falls below the limit when the vehicle slides sideways or backwards.
            IsActive = !isStraight && forwardSpeed > MinSpeed;
        }

        var change = BlendRate * PhysicsWorld.TimeStep;
        SteeringShare = Math.Clamp(SteeringShare + (IsActive ? change : -change), 0f, 1f);
    }

    /// <param name="steering">The position of the steering wheel.</param>
    /// <param name="movementAngle">The movement of the front axle in radians, positive to the right.</param>
    /// <param name="peakSlipAngle">The slip angle with the most grip.</param>
    /// <returns>
    /// The angle of the front wheels in radians, positive to the right. They point along the movement and turn into the
    /// curve as far as the driver steers.
    /// </returns>
    public float GetWheelAngle(float steering, float movementAngle, float peakSlipAngle) =>
        movementAngle - direction * peakSlipAngle * (0.5f + 0.5f * GetInwardSteering(steering));

    /// <returns>1 for steering fully into the curve, -1 for steering fully against it.</returns>
    private float GetInwardSteering(float steering) => -steering * direction;

    private void TryStart(in VehicleInput input, float slideAngle, float forwardSpeed)
    {
        if (forwardSpeed < MinStartSpeed)
        {
            return;
        }

        if (MathF.Abs(slideAngle) > StartAngle)
        {
            IsActive = true;
            direction = MathF.Sign(slideAngle);
        }
        else if (input.Handbrake && MathF.Abs(input.Steering) > MinStartSteering)
        {
            IsActive = true;
            direction = -MathF.Sign(input.Steering);
        }
    }
}
