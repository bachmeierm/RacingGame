using System.Numerics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>The values that define how a vehicle drives.</summary>
public sealed record VehicleSettings
{
    /// <summary>The mass in kg.</summary>
    public required float Mass { get; init; }

    /// <summary>The edge lengths of the body without wheels. Its center is the center of mass.</summary>
    public required Vector3 BodySize { get; init; }

    /// <summary>The friction coefficient of the body when it touches the world.</summary>
    public required float BodyFriction { get; init; }

    /// <summary>The distance between the front and the rear axle.</summary>
    public required float Wheelbase { get; init; }

    /// <summary>The distance between the left and the right wheels.</summary>
    public required float TrackWidth { get; init; }

    public required float WheelRadius { get; init; }

    /// <summary>The height of the upper end of the springs above the center of mass.</summary>
    public required float SuspensionMountHeight { get; init; }

    /// <summary>The distance from the upper end of a relaxed spring to the center of the wheel.</summary>
    public required float SuspensionLength { get; init; }

    /// <summary>The stiffness of the spring of one wheel in N/m.</summary>
    public required float SpringStiffness { get; init; }

    /// <summary>The damping of one wheel in Ns/m.</summary>
    public required float SpringDamping { get; init; }

    /// <summary>The time from 0 to 100 km/h in seconds.</summary>
    public required float AccelerationTime { get; init; }

    public required float TopSpeedKmh { get; init; }

    public required float ReverseTopSpeedKmh { get; init; }

    /// <summary>The distance in meters to stop from 100 km/h.</summary>
    public required float BrakingDistance { get; init; }

    /// <summary>The deceleration without throttle in m/s², in addition to the drag of the air.</summary>
    public required float CoastingDeceleration { get; init; }

    /// <summary>The share of the engine force on the front axle, 0 is rear-wheel drive.</summary>
    public required float FrontDriveShare { get; init; }

    /// <summary>The friction coefficient of the front tires.</summary>
    public required float FrontGrip { get; init; }

    /// <summary>The friction coefficient of the rear tires. More than in front keeps the vehicle stable.</summary>
    public required float RearGrip { get; init; }

    /// <summary>The slip angle at which the tires have the most lateral grip.</summary>
    public required float PeakSlipAngleDegrees { get; init; }

    /// <summary>The share of the lateral grip that remains when the tires slide.</summary>
    public required float SlidingGrip { get; init; }

    /// <summary>
    /// The height at which lateral forces act, from 0 (ground, realistic) to 1 (center of mass, no roll). Keeps
    /// vehicles with a lot of grip from tipping over.
    /// </summary>
    public required float LateralForceHeight { get; init; }

    /// <summary>The steering angle at low speed. It decreases at higher speeds.</summary>
    public required float MaxSteeringAngleDegrees { get; init; }

    /// <summary>The speed of the steering, 1 moves it from the center to one side in a second.</summary>
    public required float SteeringRate { get; init; }
}
