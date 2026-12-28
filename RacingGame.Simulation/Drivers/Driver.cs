using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Drivers;

/// <summary>Drives a vehicle along a racing line with the same controls as a player.</summary>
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

    // The throttle that holds the speed in a drift, and its change for each m/s that the car is too slow or too fast.
    private const float DriftThrottle = 0.9f;
    private const float DriftPedalGain = 0.25f;

    private const float MinSpeed = 1f;

    private readonly Vehicle vehicle;

    /// <param name="vehicle">The car to drive.</param>
    /// <param name="line">The line to follow.</param>
    public Driver(Vehicle vehicle, RacingLine line)
    {
        this.vehicle = vehicle;
        Line = line;
        FindLine();
    }

    /// <summary>The input that keeps a vehicle in its place.</summary>
    public static VehicleInput Waiting { get; } = new(Throttle: 0f, Brake: 0f, Steering: 0f, Handbrake: true);

    /// <summary>Can be replaced at any time by another line along the same road.</summary>
    public RacingLine Line { get; set; }

    /// <summary>The index of the point of the line next to the car.</summary>
    public int Closest { get; private set; }

    /// <summary>Finds the place on the line again after the vehicle was moved. Checks all points.</summary>
    public void FindLine()
    {
        Closest = 0;

        for (var i = 1; i < Line.Points.Length; i++)
        {
            if (GetDistanceSquared(i) < GetDistanceSquared(Closest))
            {
                Closest = i;
            }
        }
    }

    /// <summary>Sets the input of the vehicle for the next step. At the end of the line, the vehicle stops.</summary>
    public void Update()
    {
        FollowLine();

        if (Line.Points[Closest].Speed == 0f)
        {
            vehicle.Input = Waiting;
            return;
        }

        var body = vehicle.Body;
        var forward = Vector3.Transform(-Vector3.UnitZ, body.Pose.Orientation);
        var right = Vector3.Transform(Vector3.UnitX, body.Pose.Orientation);
        var speed = body.LinearVelocity.Length();
        var sideAcceleration = GetSideAcceleration(body, forward, right, speed);

        var drift = Line.Points[GetIndexAhead(speed * DriftLeadTime)].Drift;
        vehicle.Input = drift != 0
            ? GetDriftInput(drift, sideAcceleration)
            : GetGripInput(body, forward, right, sideAcceleration);
    }

    private void FollowLine()
    {
        while (Closest < Line.Points.Length - 1 && GetDistanceSquared(Closest + 1) <= GetDistanceSquared(Closest))
        {
            Closest++;
        }

        while (Closest > 0 && GetDistanceSquared(Closest - 1) < GetDistanceSquared(Closest))
        {
            Closest--;
        }
    }

    private float GetDistanceSquared(int index) =>
        (Line.Points[index].Position - vehicle.Body.Pose.Position).LengthSquared();

    private int GetIndexAhead(float distance)
    {
        var index = Closest;

        while (distance > 0f && index < Line.Points.Length - 1)
        {
            distance -= Line.Points[index].Step;
            index++;
        }

        return index;
    }

    /// <returns>The acceleration to the right that leads on an arc to the line ahead.</returns>
    private float GetSideAcceleration(in RigidBody body, Vector3 forward, Vector3 right, float speed)
    {
        var aim = Line.Points[GetIndexAhead(AimDistance + speed * AimTime)].Position - body.Pose.Position;
        var direction = speed > MinSpeed ? body.LinearVelocity / speed : forward;
        var side = Vector3.Normalize(Vector3.Cross(direction, Vector3.Cross(right, forward)));
        var across = Vector3.Dot(aim, side);

        return 2f * across / aim.LengthSquared() * MathF.Max(speed * speed, MinSpeed);
    }

    private VehicleInput GetGripInput(in RigidBody body, Vector3 forward, Vector3 right, float sideAcceleration)
    {
        var settings = vehicle.Settings;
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

        var pedals = GetPlannedBraking() + (Line.Points[Closest].Speed - forwardSpeed) * PedalGain;

        return new VehicleInput(Math.Clamp(pedals, 0f, 1f), Math.Clamp(-pedals, 0f, 1f), steering);
    }

    /// <returns>The pedal travel that follows the falling speed of the line, from -1 to 0.</returns>
    private float GetPlannedBraking()
    {
        var here = Line.Points[Closest];
        var next = Line.Points[Math.Min(Closest + 1, Line.Points.Length - 1)];
        var acceleration = (next.Speed * next.Speed - here.Speed * here.Speed) / (2f * here.Step);

        return Math.Clamp(acceleration / vehicle.Settings.BrakingDeceleration, -1f, 0f);
    }

    /// <summary>
    /// The throttle holds the angle, the steering holds the line: with more of it the car turns tighter and slows down.
    /// </summary>
    private VehicleInput GetDriftInput(int drift, float sideAcceleration)
    {
        var planned = Line.Points[Closest];
        var missing = -drift * sideAcceleration - planned.Curvature.Length() * planned.Speed * planned.Speed;
        var steering = Math.Clamp(DriftSteering + missing * DriftSteeringGain, 0f, 1f);

        var pedals = DriftThrottle + (planned.Speed - vehicle.Body.LinearVelocity.Length()) * DriftPedalGain;

        return new VehicleInput(
            Throttle: Math.Clamp(pedals, 0f, 1f),
            Brake: Math.Clamp(-pedals, 0f, 1f),
            Steering: -drift * steering,
            Handbrake: vehicle.SlideAngle * drift < HandbrakeAngle);
    }
}
