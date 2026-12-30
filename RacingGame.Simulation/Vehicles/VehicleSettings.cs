using System.Numerics;
using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Vehicles;

/// <summary>The values that define how a vehicle drives.</summary>
public sealed record VehicleSettings
{
    /// <summary>Acceleration and braking distance refer to this speed, 100 km/h in m/s.</summary>
    internal const float ReferenceSpeed = 100f / 3.6f;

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

    /// <summary>
    /// The height of the box that touches the world, relative to the body. Less than 1 lets a leaning car pass over
    /// curbs.
    /// </summary>
    [ValueRange(0.5f, 1f)]
    public required float CollisionHeightShare { get; init; }

    [JsonIgnore]
    public Vector3 BodySize => new(BodyWidth, BodyHeight, BodyLength);

    [JsonIgnore]
    public Vector3 CollisionSize => BodySize with { Y = BodyHeight * CollisionHeightShare };

    /// <summary>The deceleration in m/s² that results from the <see cref="BrakingDistance"/>.</summary>
    [JsonIgnore]
    public float BrakingDeceleration => ReferenceSpeed * ReferenceSpeed / (2f * BrakingDistance);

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

    /// <summary>
    /// The share of the engine force that a better gearbox adds at a standstill, less the faster the car is. Shortens
    /// the <see cref="AccelerationTime"/>.
    /// </summary>
    [ValueRange(0f, 2f)]
    public required float LowSpeedThrust { get; init; }

    /// <summary>
    /// The share of the engine force that a turbo adds at two thirds of the top speed, less at other speeds.
    /// </summary>
    [ValueRange(0f, 2f)]
    public required float HighSpeedThrust { get; init; }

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

    /// <summary>The share of the grip that remains on loose ground.</summary>
    [ValueRange(0.2f, 1f)]
    public required float LooseGrip { get; init; }

    /// <summary>The force with which loose ground slows a wheel down as a share of its load.</summary>
    [ValueRange(0f, 0.5f)]
    public required float LooseResistance { get; init; }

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

    /// <summary>The share of the rear grip that remains while the handbrake is pulled.</summary>
    [ValueRange(0.1f, 1f)]
    public required float HandbrakeGrip { get; init; }

    /// <summary>The slide angle of a drift with full throttle and full steering.</summary>
    [ValueRange(10f, 60f, "°")]
    public required float DriftAngleDegrees { get; init; }

    /// <summary>How much the vehicle helps to hold the drift, from 0 (not at all) to 1.</summary>
    [ValueRange(0f, 1f)]
    public required float DriftAssist { get; init; }

    /// <summary>How quickly the slide angle follows the driver.</summary>
    [ValueRange(0.5f, 8f, "1/s")]
    public required float DriftRate { get; init; }

    /// <summary>How quickly a drift fades out with throttle but without steering.</summary>
    [ValueRange(0.2f, 8f, "1/s")]
    public required float DriftFadeRate { get; init; }

    /// <summary>How quickly the vehicle follows the driver in the air. 0 turns the control off.</summary>
    [ValueRange(0f, 8f, "1/s")]
    public required float AirControl { get; init; }

    /// <summary>How far throttle and brake tilt the vehicle in the air.</summary>
    [ValueRange(0f, 45f, "°")]
    public required float AirPitchDegrees { get; init; }

    /// <summary>How quickly full steering turns the vehicle in the air.</summary>
    [ValueRange(0f, 180f, "°/s")]
    public required float AirTurnSpeedDegrees { get; init; }

    /// <summary>The speed of the engine while it idles. Gears and engine speed do not change how it drives.</summary>
    [ValueRange(500f, 2000f, "1/min")]
    public required float IdleRpm { get; init; }

    /// <summary>The engine speed at which the next gear follows.</summary>
    [ValueRange(4000f, 12_000f, "1/min")]
    public required float RedlineRpm { get; init; }

    /// <summary>The speed at which the first gear reaches the redline.</summary>
    [ValueRange(30f, 100f, "km/h")]
    public required float FirstGearTopSpeedKmh { get; init; }

    /// <summary>The shortest time between two gears.</summary>
    [ValueRange(0.05f, 1f, "s")]
    public required float ShiftTime { get; init; }

    [ValueRange(120f, 450f, "km/h")]
    public required float BoostTopSpeedKmh { get; init; }

    /// <summary>The additional acceleration of the boost at low speed.</summary>
    [ValueRange(0f, 20f, "m/s²")]
    public required float BoostAcceleration { get; init; }

    /// <summary>The time that a full boost lasts.</summary>
    [ValueRange(1f, 20f, "s")]
    public required float BoostDuration { get; init; }

    /// <summary>The share of the boost that a drift fills per second.</summary>
    [ValueRange(0f, 1f, "1/s")]
    public required float BoostFromDrift { get; init; }

    /// <summary>The share of the boost that driving fast on the wrong side of a street fills per second.</summary>
    [ValueRange(0f, 1f, "1/s")]
    public required float BoostFromOncoming { get; init; }

    /// <summary>The share of the boost for passing another car closely.</summary>
    [ValueRange(0f, 1f)]
    public required float BoostFromNearMiss { get; init; }

    /// <summary>The share of the boost for knocking over something beside the street.</summary>
    [ValueRange(0f, 0.2f)]
    public required float BoostFromKnockOver { get; init; }

    /// <summary>The share of the boost that high speed fills per second.</summary>
    [ValueRange(0f, 1f, "1/s")]
    public required float BoostFromSpeed { get; init; }

    /// <summary>The speed above which the boost fills.</summary>
    [ValueRange(50f, 450f, "km/h")]
    public required float BoostFromSpeedStartKmh { get; init; }
}
