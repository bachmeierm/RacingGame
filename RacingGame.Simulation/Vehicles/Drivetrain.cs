namespace RacingGame.Simulation.Vehicles;

/// <summary>Derives engine, brakes and air drag from the performance that the settings ask for.</summary>
internal sealed class Drivetrain
{
    private const float MetersPerSecondPerKmh = 1f / 3.6f;

    // Below this speed the brake pedal drives backwards, and the throttle forwards again.
    private const float DirectionChangeSpeed = 0.5f;

    private readonly float engineForce;
    private readonly float lowSpeedThrust;
    private readonly float highSpeedThrust;
    private readonly float topSpeed;
    private readonly float brakeForce;
    private readonly float coastingForce;
    private readonly float dragCoefficient;
    private readonly float reverseTopSpeed;
    private readonly float boostForce;
    private readonly float boostForceAtTopSpeed;
    private readonly float boostTopSpeed;

    public Drivetrain(VehicleSettings settings)
    {
        // A constant force F against the drag c * v² gives v(t) = top * tanh(F / (m * top) * t) with c = F / top².
        topSpeed = settings.TopSpeedKmh * MetersPerSecondPerKmh;
        var acceleration =
            topSpeed * MathF.Atanh(VehicleSettings.ReferenceSpeed / topSpeed) / settings.AccelerationTime;

        engineForce = settings.Mass * acceleration;
        lowSpeedThrust = settings.LowSpeedThrust;
        highSpeedThrust = settings.HighSpeedThrust;
        dragCoefficient = engineForce / (topSpeed * topSpeed);
        brakeForce = settings.Mass * settings.BrakingDeceleration;
        coastingForce = settings.Mass * settings.CoastingDeceleration;
        reverseTopSpeed = settings.ReverseTopSpeedKmh * MetersPerSecondPerKmh;

        // At the top speed with boost, engine and boost together balance the drag.
        boostTopSpeed = settings.BoostTopSpeedKmh * MetersPerSecondPerKmh;
        boostForce = settings.Mass * settings.BoostAcceleration;
        boostForceAtTopSpeed = MathF.Max(GetDrag(boostTopSpeed) - engineForce, 0f);
    }

    /// <param name="input">The pedals.</param>
    /// <param name="forwardSpeed">The speed in m/s, negative while driving backwards.</param>
    /// <returns>The force that all wheels together should transfer to the ground.</returns>
    public WheelDemand GetDemand(in VehicleInput input, float forwardSpeed)
    {
        var pedals = input.Throttle - input.Brake;

        if (pedals * forwardSpeed < 0f && MathF.Abs(forwardSpeed) > DirectionChangeSpeed)
        {
            return new WheelDemand(Drive: 0f, Brake: MathF.Abs(pedals) * brakeForce);
        }

        var drive = pedals * engineForce;

        if (pedals < 0f)
        {
            var share = forwardSpeed / reverseTopSpeed;
            drive *= MathF.Max(1f - share * share, 0f);
        }
        else
        {
            drive *= GetThrustFactor(forwardSpeed);
        }

        return new WheelDemand(drive, Brake: coastingForce * (1f - MathF.Abs(pedals)));
    }

    /// <returns>The additional forward force of the boost.</returns>
    public float GetBoostForce(float speed)
    {
        var share = speed / boostTopSpeed;
        return MathF.Max(float.Lerp(boostForce, boostForceAtTopSpeed, share * share), 0f);
    }

    /// <summary>
    /// What gearbox and turbo add to the constant force of the engine. Both add nothing at the top speed, so it stays
    /// where the settings want it.
    /// </summary>
    private float GetThrustFactor(float forwardSpeed)
    {
        var share = Math.Clamp(forwardSpeed / topSpeed, 0f, 1f);
        var rest = 1f - share;

        // The second curve has its maximum of 1 at two thirds of the top speed.
        return 1f + lowSpeedThrust * rest * rest + highSpeedThrust * 6.75f * share * share * rest;
    }

    /// <returns>The force of the air against the movement.</returns>
    public float GetDrag(float speed) => dragCoefficient * speed * speed;
}
