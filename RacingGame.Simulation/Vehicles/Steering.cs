using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>Turns the input into the angle of the front wheels.</summary>
internal sealed class Steering(VehicleSettings settings)
{
    // Below this speed the direction of movement says nothing about a slide.
    private const float MinSlideSpeed = 3f;

    /// <summary>The position of the steering wheel from -1 (left) to 1 (right).</summary>
    private float position;

    /// <summary>Can be replaced at any time.</summary>
    public VehicleSettings Settings { get; set; } = settings;

    /// <summary>The angle of the front wheels in radians, positive to the right.</summary>
    public float Angle { get; private set; }

    /// <summary>The value of <see cref="Angle"/> before the last step.</summary>
    public float PreviousAngle { get; private set; }

    public void Reset()
    {
        position = 0f;
        Angle = 0f;
        PreviousAngle = 0f;
    }

    /// <param name="input">The desired position from -1 (left) to 1 (right).</param>
    /// <param name="forwardSpeed">The speed of the vehicle along its direction.</param>
    /// <param name="frontSideSpeed">The speed of the front axle to the right.</param>
    /// <param name="drift">Takes over the front wheels in a drift.</param>
    public void Update(float input, float forwardSpeed, float frontSideSpeed, Drift drift)
    {
        // Smooths the hard steps of a keyboard.
        var maxChange = Settings.SteeringRate * PhysicsWorld.TimeStep;
        position += Math.Clamp(input - position, -maxChange, maxChange);

        PreviousAngle = Angle;
        Angle = position * GetLimit(Settings, forwardSpeed, frontSideSpeed, position);

        var driftShare = drift.SteeringShare * Settings.DriftAssist;

        if (driftShare > 0f)
        {
            var movementAngle = MathF.Atan2(frontSideSpeed, MathF.Abs(forwardSpeed));
            var driftAngle = drift.GetWheelAngle(
                position, movementAngle, float.DegreesToRadians(Settings.PeakSlipAngleDegrees));
            var maxAngle = float.DegreesToRadians(Settings.MaxSteeringAngleDegrees);

            Angle = float.Lerp(Angle, Math.Clamp(driftAngle, -maxAngle, maxAngle), driftShare);
        }
    }

    /// <param name="settings">The vehicle.</param>
    /// <param name="forwardSpeed">The speed of the vehicle along its direction.</param>
    /// <param name="frontSideSpeed">The speed of the front axle to the right.</param>
    /// <param name="direction">Negative for steering to the left, positive to the right.</param>
    /// <returns>The largest angle of the front wheels in radians without a drift.</returns>
    public static float GetLimit(VehicleSettings settings, float forwardSpeed, float frontSideSpeed, float direction)
    {
        // The angle of the tightest curve that the grip allows at this speed. More would only make the tires slide.
        var gripAcceleration = settings.FrontGrip * -PhysicsWorld.Gravity.Y;
        var limit = MathF.Atan2(settings.Wheelbase * gripAcceleration, forwardSpeed * forwardSpeed) +
                    float.DegreesToRadians(settings.PeakSlipAngleDegrees);

        // Steering into a slide has to reach the direction of movement first.
        if (forwardSpeed > MinSlideSpeed && frontSideSpeed * direction > 0f)
        {
            limit += MathF.Atan2(MathF.Abs(frontSideSpeed), forwardSpeed);
        }

        return MathF.Min(limit, float.DegreesToRadians(settings.MaxSteeringAngleDegrees));
    }
}
