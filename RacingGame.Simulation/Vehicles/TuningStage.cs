namespace RacingGame.Simulation.Vehicles;

/// <summary>
/// One stage of a part and what it changes compared to the stock car. Everything that a part does not affect keeps
/// its default. The next stage replaces this one.
/// </summary>
public sealed record TuningStage
{
    /// <summary>In $.</summary>
    public required int Price { get; init; }

    /// <summary>The factor for the thrust at every speed.</summary>
    public float Thrust { get; init; } = 1f;

    /// <summary>The increase of the top speed, with and without boost.</summary>
    public float TopSpeedKmh { get; init; }

    /// <summary>See <see cref="VehicleSettings.LowSpeedThrust"/>.</summary>
    public float LowSpeedThrust { get; init; }

    /// <summary>See <see cref="VehicleSettings.HighSpeedThrust"/>.</summary>
    public float HighSpeedThrust { get; init; }

    /// <summary>The factor for the time between two gears.</summary>
    public float ShiftTime { get; init; } = 1f;

    /// <summary>The factor for the grip of all tires.</summary>
    public float Grip { get; init; } = 1f;

    /// <summary>The factor for the distance to stop.</summary>
    public float BrakingDistance { get; init; } = 1f;

    /// <summary>The factor for the speed of the steering.</summary>
    public float Steering { get; init; } = 1f;

    /// <summary>The factor for how far the body leans in curves.</summary>
    public float Roll { get; init; } = 1f;

    /// <summary>The factor for the force of the boost.</summary>
    public float BoostPower { get; init; } = 1f;

    /// <summary>The factor for the time that a full boost lasts.</summary>
    public float BoostDuration { get; init; } = 1f;

    /// <returns>The car with this part.</returns>
    internal VehicleSettings Apply(VehicleSettings car) => car with
    {
        AccelerationTime = car.AccelerationTime / Thrust,
        TopSpeedKmh = car.TopSpeedKmh + TopSpeedKmh,
        BoostTopSpeedKmh = car.BoostTopSpeedKmh + TopSpeedKmh,
        LowSpeedThrust = car.LowSpeedThrust + LowSpeedThrust,
        HighSpeedThrust = car.HighSpeedThrust + HighSpeedThrust,
        ShiftTime = car.ShiftTime * ShiftTime,
        FrontGrip = car.FrontGrip * Grip,
        RearGrip = car.RearGrip * Grip,
        BrakingDistance = car.BrakingDistance * BrakingDistance,
        SteeringRate = car.SteeringRate * Steering,
        LateralForceHeight = 1f - (1f - car.LateralForceHeight) * Roll,
        BoostAcceleration = car.BoostAcceleration * BoostPower,
        BoostDuration = car.BoostDuration * BoostDuration
    };
}
