using System.Numerics;
using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Vehicles;

/// <summary>The values that define how a vehicle drives.</summary>
public sealed record VehicleSettings
{
    /// <summary>The mass in kg.</summary>
    [ValueRange(600f, 3000f, "kg")]
    public required float Mass { get; init; }

    /// <summary>The width of the body without wheels. Its center is the center of mass.</summary>
    [ValueRange(1f, 3f, "m")]
    public required float BodyWidth { get; init; }

    [ValueRange(0.3f, 2f, "m")]
    public required float BodyHeight { get; init; }

    [ValueRange(2f, 8f, "m")]
    public required float BodyLength { get; init; }

    [JsonIgnore]
    public Vector3 BodySize => new(BodyWidth, BodyHeight, BodyLength);

    /// <summary>The friction coefficient of the body when it touches the world.</summary>
    [ValueRange(0f, 1.5f)]
    public required float BodyFriction { get; init; }

    /// <summary>The distance between the front and the rear axle.</summary>
    [ValueRange(1.5f, 5f, "m")]
    public required float Wheelbase { get; init; }

    /// <summary>The distance between the left and the right wheels.</summary>
    [ValueRange(1f, 2.5f, "m")]
    public required float TrackWidth { get; init; }

    [ValueRange(0.2f, 0.6f, "m")]
    public required float WheelRadius { get; init; }

    /// <summary>The height of the upper end of the springs above the center of mass.</summary>
    [ValueRange(-0.3f, 0.5f, "m")]
    public required float SuspensionMountHeight { get; init; }

    /// <summary>The distance from the upper end of a relaxed spring to the center of the wheel.</summary>
    [ValueRange(0.1f, 0.6f, "m")]
    public required float SuspensionLength { get; init; }

    /// <summary>The stiffness of the spring of one wheel in N/m.</summary>
    [ValueRange(10_000f, 150_000f, "N/m")]
    public required float SpringStiffness { get; init; }

    /// <summary>The damping of one wheel in Ns/m.</summary>
    [ValueRange(1_500f, 15_000f, "Ns/m")]
    public required float SpringDamping { get; init; }

    /// <summary>The time from 0 to 100 km/h in seconds.</summary>
    [ValueRange(1.5f, 15f, "s")]
    public required float AccelerationTime { get; init; }

    [ValueRange(120f, 450f, "km/h")]
    public required float TopSpeedKmh { get; init; }

    [ValueRange(10f, 100f, "km/h")]
    public required float ReverseTopSpeedKmh { get; init; }

    /// <summary>The distance in meters to stop from 100 km/h.</summary>
    [ValueRange(20f, 80f, "m")]
    public required float BrakingDistance { get; init; }

    /// <summary>The deceleration without throttle in m/s², in addition to the drag of the air.</summary>
    [ValueRange(0f, 5f, "m/s²")]
    public required float CoastingDeceleration { get; init; }

    /// <summary>The share of the engine force on the front axle, 0 is rear-wheel drive.</summary>
    [ValueRange(0f, 1f)]
    public required float FrontDriveShare { get; init; }

    /// <summary>The friction coefficient of the front tires.</summary>
    [ValueRange(0.3f, 3f)]
    public required float FrontGrip { get; init; }

    /// <summary>The friction coefficient of the rear tires. More than in front keeps the vehicle stable.</summary>
    [ValueRange(0.3f, 3f)]
    public required float RearGrip { get; init; }

    /// <summary>The slip angle at which the tires have the most lateral grip.</summary>
    [ValueRange(2f, 20f, "°")]
    public required float PeakSlipAngleDegrees { get; init; }

    /// <summary>The share of the lateral grip that remains when the tires slide.</summary>
    [ValueRange(0.3f, 1f)]
    public required float SlidingGrip { get; init; }

    /// <summary>
    /// The height at which lateral forces act, from 0 (ground, realistic) to 1 (center of mass, no roll). Keeps
    /// vehicles with a lot of grip from tipping over.
    /// </summary>
    [ValueRange(0f, 1f)]
    public required float LateralForceHeight { get; init; }

    /// <summary>The steering angle at low speed. It decreases at higher speeds.</summary>
    [ValueRange(10f, 60f, "°")]
    public required float MaxSteeringAngleDegrees { get; init; }

    /// <summary>The speed of the steering, 1 moves it from the center to one side in a second.</summary>
    [ValueRange(1f, 20f, "1/s")]
    public required float SteeringRate { get; init; }
}
