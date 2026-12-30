using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Crashes;

/// <summary>Notices a car that lies on its roof and does not get up again.</summary>
internal struct Rollover
{
    // A car whose roof points down like this for this time in seconds.
    private const float MinUpright = 0.3f;
    private const float MaxTime = 2f;

    private float time;

    /// <summary>Must be called once in every step.</summary>
    /// <returns>True if the car has lain on its roof for too long.</returns>
    public bool Step(in RigidBody body)
    {
        var isUpright = Vector3.Transform(Vector3.UnitY, body.Pose.Orientation).Y > MinUpright;
        time = isUpright ? 0f : time + PhysicsWorld.TimeStep;

        return time > MaxTime;
    }
}
