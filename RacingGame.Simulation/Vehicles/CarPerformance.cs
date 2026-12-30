using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>What a driver wants to know about a car.</summary>
/// <param name="SprintTime">From 0 to 100 km/h in seconds.</param>
/// <param name="PassingTime">From 100 to 200 km/h in seconds.</param>
/// <param name="TopSpeedKmh">Without boost.</param>
/// <param name="Grip">The lateral acceleration in g.</param>
/// <param name="BrakingDistance">From 100 km/h in meters.</param>
/// <param name="SteeringTime">From straight ahead to full steering in seconds.</param>
/// <param name="BoostSpeed">What a full boost adds in empty space in m/s.</param>
public readonly record struct CarPerformance(
    float SprintTime,
    float PassingTime,
    float TopSpeedKmh,
    float Grip,
    float BrakingDistance,
    float SteeringTime,
    float BoostSpeed)
{
    /// <summary>Calculates the values on an even road.</summary>
    public static CarPerformance Of(VehicleSettings car)
    {
        var drivetrain = new Drivetrain(car);
        var sprintTime = GetTime(car, drivetrain, 0f, VehicleSettings.ReferenceSpeed);

        return new CarPerformance(
            sprintTime,
            GetTime(car, drivetrain, VehicleSettings.ReferenceSpeed, 2f * VehicleSettings.ReferenceSpeed),
            car.TopSpeedKmh,
            car.FrontGrip,
            car.BrakingDistance,
            1f / car.SteeringRate,
            car.BoostAcceleration * car.BoostDuration);
    }

    private static float GetTime(VehicleSettings car, Drivetrain drivetrain, float from, float to)
    {
        var time = 0f;
        var throttle = new VehicleInput(Throttle: 1f, Brake: 0f, Steering: 0f);

        for (var speed = from; speed < to; time += PhysicsWorld.TimeStep)
        {
            var force = drivetrain.GetDemand(throttle, speed).Drive - drivetrain.GetDrag(speed);
            speed += force / car.Mass * PhysicsWorld.TimeStep;
        }

        return time;
    }
}
