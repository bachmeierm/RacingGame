using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Drivers;

/// <summary>Drives a vehicle along a line with the same controls as a player.</summary>
/// <remarks>
/// The steering chooses the side force of the front tires that leads back to the line. That works in the same way with
/// and without a drift, because the direction of the wheels follows from the movement and not from the car.
/// </remarks>
public sealed class Driver
{
    // The driver aims at a point of the line that is this far ahead, in meters and in seconds.
    private const float AimDistance = 4f;
    private const float AimTime = 0.3f;

    // Pedal travel for each m/s that the car is too slow or too fast.
    private const float PedalGain = 0.5f;

    // The driver starts and ends a drift this long before the curve does, in seconds.
    private const float DriftLeadTime = 0.25f;

    // The handbrake is pulled until the car slides at this angle in radians.
    private const float HandbrakeAngle = 0.3f;

    // The steering that holds a drift on the line, and its change for each m/s² of missing side acceleration.
    private const float DriftSteering = 0.8f;
    private const float DriftSteeringGain = 0.1f;

    // The acceleration that holds the speed in a drift as a share of the grip, and the change of the pedals for each
    // m/s that the car is too slow or too fast.
    private const float DriftAcceleration = 0.435f;
    private const float DriftPedalGain = 0.25f;

    private const float MinSpeed = 1f;

    // A drift needs at least this share of the planned speed. A slower car drives through the curve normally.
    private const float MinDriftSpeedShare = 0.8f;

    // The driver counts as braking from this pedal travel on.
    private const float MinBraking = 0.3f;

    private readonly LineTracker tracker;

    /// <param name="vehicle">The car to drive.</param>
    /// <param name="line">The line to follow.</param>
    public Driver(Vehicle vehicle, IDrivingLine line)
    {
        tracker = new LineTracker(vehicle, line);
    }

    /// <summary>The input that keeps a vehicle in its place.</summary>
    public static VehicleInput Waiting { get; } = new(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);

    /// <summary>The index of the point of the line next to the car.</summary>
    public int Closest => tracker.Closest;

    /// <summary>Whether the planned speed falls here.</summary>
    internal bool IsBraking => tracker.Point.Speed > 0f && GetPlannedBraking() < -MinBraking;

    /// <summary>Where the vehicle is.</summary>
    internal LineTracker Tracker => tracker;

    private Vehicle Vehicle => tracker.Vehicle;

    /// <summary>Sets the input of the vehicle for the next step. At the end of the line, the vehicle stops.</summary>
    public void Update(in DriverOrder order)
    {
        tracker.Follow();

        if (tracker.Point.Speed == 0f)
        {
            Vehicle.Input = Waiting;
            return;
        }

        var body = Vehicle.Body;
        var forward = Vector3.Transform(-Vector3.UnitZ, body.Pose.Orientation);
        var right = Vector3.Transform(Vector3.UnitX, body.Pose.Orientation);
        var speed = body.LinearVelocity.Length();
        var sideAcceleration = GetSideAcceleration(body, forward, right, speed, order.Offset);
        var plannedSpeed = GetPlannedSpeed(order);

        var drift = tracker.GetPointAhead(speed * DriftLeadTime).Drift;
        var canDrift = Vehicle.IsDrifting || MathF.Min(speed, order.MaxSpeed) >= plannedSpeed * MinDriftSpeedShare;

        Vehicle.Input = drift != 0 && canDrift
            ? GetDriftInput(drift, sideAcceleration, MathF.Min(plannedSpeed, order.MaxSpeed))
            : GetGripInput(body, forward, right, sideAcceleration, plannedSpeed, order.MaxSpeed);
    }

    /// <returns>The speed of the line, less on the inside of a curve because it is tighter there.</returns>
    private float GetPlannedSpeed(in DriverOrder order)
    {
        ref readonly var point = ref tracker.Point;
        var inside = Vector3.Dot(point.Curvature, point.Right) * order.Offset;

        return point.Speed * order.SpeedScale * MathF.Sqrt(Math.Clamp(1f - inside, 0f, 1f));
    }

    /// <returns>The acceleration to the right that leads on an arc to the line ahead.</returns>
    private float GetSideAcceleration(
        in RigidBody body, Vector3 forward, Vector3 right, float speed, float offset)
    {
        ref readonly var target = ref tracker.GetPointAhead(AimDistance + speed * AimTime);
        var aim = target.Position + target.Right * offset - body.Pose.Position;
        var direction = speed > MinSpeed ? body.LinearVelocity / speed : forward;
        var side = Vector3.Normalize(Vector3.Cross(direction, Vector3.Cross(right, forward)));
        var across = Vector3.Dot(aim, side);

        return 2f * across / aim.LengthSquared() * MathF.Max(speed * speed, MinSpeed);
    }

    private VehicleInput GetGripInput(
        in RigidBody body,
        Vector3 forward,
        Vector3 right,
        float sideAcceleration,
        float plannedSpeed,
        float maxSpeed)
    {
        var settings = Vehicle.Settings;
        var frontVelocity = body.GetVelocityAt(forward * (settings.Wheelbase / 2f));
        var forwardSpeed = Vector3.Dot(frontVelocity, forward);
        var sideSpeed = Vector3.Dot(frontVelocity, right);

        var share = sideAcceleration / (settings.FrontGrip * -PhysicsWorld.Gravity.Y);
        var slip = Tire.GetSlip(MathF.Min(MathF.Abs(share), 1f)) *
                   float.DegreesToRadians(settings.PeakSlipAngleDegrees);
        var wheelAngle = MathF.Atan2(sideSpeed, MathF.Max(MathF.Abs(forwardSpeed), MinSpeed)) +
                         MathF.CopySign(slip, share);
        var steering = Math.Clamp(
            wheelAngle / Steering.GetLimit(settings, forwardSpeed, sideSpeed, wheelAngle), -1f, 1f);

        var pedals = MathF.Min(
            GetPlannedBraking() + (plannedSpeed - forwardSpeed) * PedalGain, (maxSpeed - forwardSpeed) * PedalGain);

        return new VehicleInput(Math.Clamp(pedals, 0f, 1f), Math.Clamp(-pedals, 0f, 1f), steering);
    }

    /// <returns>The pedal travel that follows the falling speed of the line, from -1 to 0.</returns>
    private float GetPlannedBraking()
    {
        ref readonly var here = ref tracker.Point;
        ref readonly var next = ref tracker.Line.Points[tracker.Closest + 1];
        var acceleration = (next.Speed * next.Speed - here.Speed * here.Speed) / (2f * (next.Distance - here.Distance));

        return Math.Clamp(acceleration / Vehicle.Settings.BrakingDeceleration, -1f, 0f);
    }

    /// <summary>
    /// The throttle holds the angle, the steering holds the line: with more of it the car turns tighter and slows down.
    /// </summary>
    private VehicleInput GetDriftInput(int drift, float sideAcceleration, float plannedSpeed)
    {
        var planned = tracker.Point.Curvature.Length() * plannedSpeed * plannedSpeed;
        var missing = -drift * sideAcceleration - planned;
        var steering = Math.Clamp(DriftSteering + missing * DriftSteeringGain, 0f, 1f);

        var speed = Vehicle.Body.LinearVelocity.Length();

        // A strong engine needs less throttle. Too much of it pushes the car off the road.
        var throttle = DriftAcceleration * Vehicle.Settings.RearGrip * -PhysicsWorld.Gravity.Y /
                       Vehicle.GetFullAcceleration(speed);
        var pedals = MathF.Min(throttle, 1f) + (plannedSpeed - speed) * DriftPedalGain;

        // The handbrake costs speed, so a car that already drifts only uses it as long as it is too fast.
        var needsHandbrake = !Vehicle.IsDrifting || speed > plannedSpeed;

        return new VehicleInput(
            Throttle: Math.Clamp(pedals, 0f, 1f),
            Brake: Math.Clamp(-pedals, 0f, 1f),
            Steering: -drift * steering,
            Handbrake: needsHandbrake && Vehicle.SlideAngle * drift < HandbrakeAngle);
    }
}
