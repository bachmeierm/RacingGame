using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>
/// Turns a flying vehicle to the attitude that the driver wants. Without input it levels out for the landing. The
/// throttle raises the nose and the brake lowers it, both only up to a fixed angle, because most jumps are driven with
/// full throttle. Never changes the path of the flight.
/// </summary>
internal sealed class AirControl
{
    // Shorter hops over bumps are left alone.
    private const float MinAirTime = 0.1f;

    private float airTime;

    public void Reset()
    {
        airTime = 0f;
    }

    /// <param name="body">Receives the rotation.</param>
    /// <param name="settings">The settings of the vehicle.</param>
    /// <param name="input">The controls of the driver.</param>
    /// <param name="isFlying">True if neither the wheels nor the body touch anything.</param>
    public void Update(ref RigidBody body, VehicleSettings settings, in VehicleInput input, bool isFlying)
    {
        airTime = isFlying ? airTime + PhysicsWorld.TimeStep : 0f;

        if (airTime < MinAirTime)
        {
            return;
        }

        var pitch = float.DegreesToRadians(settings.AirPitchDegrees) * (input.Throttle - input.Brake);
        var turnSpeed = float.DegreesToRadians(settings.AirTurnSpeedDegrees) * -input.Steering;
        var error = GetRotationToTarget(body.Pose.Orientation, pitch);

        // A critically damped spring: reaches the target as quickly as possible without swinging past it.
        var rate = settings.AirControl;
        var acceleration = error * (rate * rate) + (Vector3.UnitY * turnSpeed - body.AngularVelocity) * (2f * rate);

        body.AngularVelocity += acceleration * PhysicsWorld.TimeStep;
    }

    /// <returns>The axis of the shortest rotation to the target, its length is the angle in radians.</returns>
    private static Vector3 GetRotationToTarget(Quaternion orientation, float pitch)
    {
        var up = Vector3.Transform(Vector3.UnitY, orientation);
        var forward = Vector3.Transform(-Vector3.UnitZ, orientation);
        var heading = new Vector3(forward.X, 0f, forward.Z);
        var headingLength = heading.Length();
        var targetUp = Vector3.UnitY;

        // A vertical vehicle has no heading and only levels out.
        if (headingLength > 0.1f)
        {
            var (sine, cosine) = MathF.SinCos(pitch);
            targetUp = Vector3.UnitY * cosine - heading * (sine / headingLength);
        }

        var axis = Vector3.Cross(up, targetUp);
        var axisLength = axis.Length();
        var angle = MathF.Atan2(axisLength, Vector3.Dot(up, targetUp));

        // Every axis is right for a vehicle that is exactly upside down. Rolling looks the most natural.
        return axisLength > 0.0001f ? axis * (angle / axisLength) : forward * angle;
    }
}
