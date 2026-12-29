using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>A movable box with evenly distributed mass.</summary>
public struct RigidBody
{
    private readonly Vector3 inverseInertia;

    /// <param name="pose">The initial position of the center and the orientation.</param>
    /// <param name="halfSize">Half of the edge lengths.</param>
    /// <param name="mass">The mass in kg.</param>
    /// <param name="friction">The friction coefficient against the static world.</param>
    public RigidBody(Pose pose, Vector3 halfSize, float mass, float friction)
        : this(pose, halfSize, massHalfSize: halfSize, mass, friction)
    {
    }

    /// <param name="pose">The initial position of the center and the orientation.</param>
    /// <param name="halfSize">Half of the edge lengths for collisions.</param>
    /// <param name="massHalfSize">Half of the edge lengths of the box that the mass fills.</param>
    /// <param name="mass">The mass in kg.</param>
    /// <param name="friction">The friction coefficient against the static world.</param>
    public RigidBody(Pose pose, Vector3 halfSize, Vector3 massHalfSize, float mass, float friction)
    {
        Pose = pose;
        HalfSize = halfSize;
        Friction = friction;
        InverseMass = 1f / mass;

        var squared = massHalfSize * massHalfSize;
        inverseInertia = new Vector3(3f / mass) /
                         new Vector3(squared.Y + squared.Z, squared.X + squared.Z, squared.X + squared.Y);
    }

    public Pose Pose { get; set; }

    /// <summary>The velocity of the center in m/s.</summary>
    public Vector3 LinearVelocity { get; set; }

    /// <summary>The rotation axis in world space, its length is the speed in rad/s.</summary>
    public Vector3 AngularVelocity { get; set; }

    public Vector3 HalfSize { get; }

    public float Friction { get; }

    /// <summary>A disabled body neither moves nor touches anything.</summary>
    public bool IsDisabled { get; set; }

    /// <summary>True for cars. Everything else bounces off breakable barriers, however fast it is.</summary>
    public bool BreaksBarriers { get; init; }

    internal float InverseMass { get; }

    /// <param name="offset">A point relative to the center.</param>
    internal readonly Vector3 GetVelocityAt(Vector3 offset) => LinearVelocity + Vector3.Cross(AngularVelocity, offset);

    /// <param name="impulse">The impulse in Ns.</param>
    /// <param name="offset">The point where it acts, relative to the center.</param>
    internal void ApplyImpulse(Vector3 impulse, Vector3 offset)
    {
        LinearVelocity += impulse * InverseMass;
        AngularVelocity += ApplyInverseInertia(Vector3.Cross(offset, impulse));
    }

    /// <returns>The change of the angular velocity caused by an angular impulse in world space.</returns>
    internal readonly Vector3 ApplyInverseInertia(Vector3 angularImpulse)
    {
        var local = Vector3.Transform(angularImpulse, Quaternion.Conjugate(Pose.Orientation));
        return Vector3.Transform(local * inverseInertia, Pose.Orientation);
    }

    /// <remarks>
    /// Ignores the gyroscopic torque. Its explicit integration is unstable, and without it cars stay calmer in the air.
    /// </remarks>
    internal void Move(float timeStep)
    {
        var orientation = Pose.Orientation;
        var spin = new Quaternion(AngularVelocity * (0.5f * timeStep), 0f) * orientation;

        Pose = new Pose(Pose.Position + LinearVelocity * timeStep, Quaternion.Normalize(orientation + spin));
    }
}
