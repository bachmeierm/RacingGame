using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Drivers;

/// <summary>Turns a vehicle that got stuck or faces the wrong way back to the racing line.</summary>
internal sealed class SelfRecovery(LineTracker tracker)
{
    // The place on the line to drive to, in meters ahead.
    private const float AimDistance = 10f;

    // A vehicle that is slower than this in m/s for this time in seconds is stuck.
    private const float StuckSpeed = 1f;
    private const float StuckTime = 1f;

    // A slow vehicle that points further away from the line than this in radians has to turn around.
    private const float TurnAroundAngle = 1.6f;
    private const float TurnAroundSpeed = 5f;

    // Below this angle and above this speed, the driver can take over.
    private const float DoneAngle = 0.5f;
    private const float DoneSpeed = 3f;

    // A vehicle that already points to the line may still have an obstacle in front of it, so it always backs off.
    private const float MinReverseTime = 1.2f;
    private const float MaxReverseTime = 1.8f;
    private const float Pedal = 0.6f;
    private const float SteeringGain = 2f;

    // Further away from the road in meters, there is no way back.
    private const float MaxDistance = 15f;

    // The share of the up direction that a vehicle on its wheels has at least.
    private const float MinUpright = 0.3f;

    private bool isActive;
    private bool isReversing;
    private float phaseTime;
    private float slowTime;

    /// <summary>True if the vehicle can no longer reach the road on its own.</summary>
    public bool IsLost
    {
        get
        {
            var pose = tracker.Vehicle.Body.Pose;
            var offset = pose.Position - tracker.Point.Position;

            return MathF.Abs(offset.Y) > RoadLevel.MaxHeightDifference ||
                   offset.Length() > MaxDistance ||
                   Vector3.Transform(Vector3.UnitY, pose.Orientation).Y < MinUpright;
        }
    }

    public void Reset()
    {
        isActive = false;
        slowTime = 0f;
    }

    /// <param name="input">The controls for the next step, only valid if the vehicle has to recover.</param>
    /// <returns>True while the vehicle recovers.</returns>
    public bool TryUpdate(out VehicleInput input)
    {
        var body = tracker.Vehicle.Body;
        var speed = body.LinearVelocity.Length();
        var angle = GetAngle(body);
        slowTime = speed < StuckSpeed ? slowTime + PhysicsWorld.TimeStep : 0f;
        phaseTime += PhysicsWorld.TimeStep;

        var isStuck = slowTime > StuckTime;

        if (!isActive)
        {
            isActive = isStuck || (speed < TurnAroundSpeed && MathF.Abs(angle) > TurnAroundAngle);
            StartPhase(reverses: true);
        }
        else if (isStuck ||
                 (isReversing && phaseTime > (MathF.Abs(angle) < DoneAngle / 2f ? MinReverseTime : MaxReverseTime)))
        {
            StartPhase(!isReversing);
        }
        else if (!isReversing && MathF.Abs(angle) < DoneAngle && speed > DoneSpeed)
        {
            isActive = false;
        }

        // Backwards, the front turns away from the side to which the wheels point.
        var steering = Math.Clamp(angle * SteeringGain, -1f, 1f);
        input = isReversing
            ? new VehicleInput(Throttle: 0f, Brake: Pedal, -steering)
            : new VehicleInput(Throttle: Pedal, Brake: 0f, steering);

        return isActive;
    }

    private void StartPhase(bool reverses)
    {
        isReversing = reverses;
        phaseTime = 0f;

        if (isActive)
        {
            slowTime = 0f;
        }
    }

    /// <returns>The angle from the direction of the vehicle to the line ahead, positive to the right.</returns>
    private float GetAngle(in RigidBody body)
    {
        var aim = tracker.GetPointAhead(AimDistance).Position - body.Pose.Position;
        var local = Vector3.Transform(aim, Quaternion.Conjugate(body.Pose.Orientation));

        return MathF.Atan2(local.X, -local.Z);
    }
}
