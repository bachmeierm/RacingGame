using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// Finds the impulses that keep bodies out of the static world and out of each other, with friction and without
/// bouncing.
/// </summary>
/// <remarks>
/// Repeatedly corrects one contact after the other (sequential impulses). A contact that is still apart only limits
/// the approach to its separation per step, which stops fast bodies before they pass through a wall.
/// </remarks>
internal sealed class ContactSolver(int capacity)
{
    /// <summary>Stands for the static world in place of the index of a body.</summary>
    public const int StaticWorld = -1;

    /// <summary>Stands for the static world and all bodies.</summary>
    public const int Anything = -2;

    private const int Nothing = -3;

    // The share of the penetration that is resolved per step, and the speed limit for it in m/s.
    private const float PushOutRate = 0.2f;
    private const float MaxPushOutSpeed = 3f;

    private readonly Constraint[] constraints = new Constraint[capacity];
    private int count;

    /// <summary>Removes the contacts of the previous step.</summary>
    public void Clear()
    {
        count = 0;
    }

    /// <param name="bodies">All bodies.</param>
    /// <param name="bodyIndex">The body that the contacts belong to.</param>
    /// <param name="obstacleIndex">The other body or <see cref="StaticWorld"/>.</param>
    /// <param name="contacts">The contacts between the two.</param>
    public void Add(ReadOnlySpan<RigidBody> bodies, int bodyIndex, int obstacleIndex, ReadOnlySpan<Contact> contacts)
    {
        if (count + contacts.Length > constraints.Length)
        {
            throw new InvalidOperationException($"The world has more than {constraints.Length} contacts.");
        }

        ref readonly var body = ref bodies[bodyIndex];

        foreach (ref readonly var contact in contacts)
        {
            var tangent1 = GetPerpendicular(contact.Normal);
            var tangent2 = Vector3.Cross(contact.Normal, tangent1);

            var constraint = new Constraint
            {
                BodyIndex = bodyIndex,
                ObstacleIndex = obstacleIndex,
                Offset = contact.Offset,
                IsLoose = contact.IsLoose,
                Separation = contact.Separation,
                Friction = body.Friction,
                Normal = new ImpulseDirection(body, contact.Offset, contact.Normal),
                Tangent1 = new ImpulseDirection(body, contact.Offset, tangent1),
                Tangent2 = new ImpulseDirection(body, contact.Offset, tangent2)
            };

            if (obstacleIndex != StaticWorld)
            {
                ref readonly var obstacle = ref bodies[obstacleIndex];
                var obstacleOffset = contact.Offset + (body.Pose.Position - obstacle.Pose.Position);

                constraint.Friction = MathF.Sqrt(body.Friction * obstacle.Friction);
                constraint.Normal.AddObstacle(obstacle, obstacleOffset);
                constraint.Tangent1.AddObstacle(obstacle, obstacleOffset);
                constraint.Tangent2.AddObstacle(obstacle, obstacleOffset);
            }

            constraints[count++] = constraint;
        }
    }

    /// <param name="bodies">All bodies. Their velocities are corrected.</param>
    /// <param name="iterations">More iterations are more accurate.</param>
    /// <param name="timeStep">The length of the step in seconds.</param>
    /// <param name="pushesOut">
    /// Adds velocity that resolves penetration. It has to be removed after moving the bodies by solving again without
    /// it, otherwise they would gain energy.
    /// </param>
    public void Solve(Span<RigidBody> bodies, int iterations, float timeStep, bool pushesOut)
    {
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            foreach (ref var constraint in constraints.AsSpan(0, count))
            {
                SolveNormal(bodies, ref constraint, timeStep, pushesOut);
                SolveFriction(bodies, ref constraint);
            }
        }
    }

    /// <returns>True if something pushed against the body in the last step.</returns>
    public bool HasContact(int bodyIndex)
    {
        foreach (ref readonly var constraint in constraints.AsSpan(0, count))
        {
            if (constraint.NormalImpulse > 0f &&
                (constraint.BodyIndex == bodyIndex || constraint.ObstacleIndex == bodyIndex))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the contact that pushed hardest against a body in the last step.</summary>
    /// <param name="bodies">All bodies.</param>
    /// <param name="bodyIndex">The body.</param>
    /// <param name="otherIndex">What it has to touch, <see cref="StaticWorld"/> or <see cref="Anything"/>.</param>
    /// <param name="contact">Receives the contact.</param>
    public bool TryGetHardestContact(
        ReadOnlySpan<RigidBody> bodies, int bodyIndex, int otherIndex, out SurfaceContact contact)
    {
        var hardest = -1;
        var impulse = 0f;

        for (var i = 0; i < count; i++)
        {
            ref readonly var candidate = ref constraints[i];

            var other = candidate.BodyIndex == bodyIndex ? candidate.ObstacleIndex
                : candidate.ObstacleIndex == bodyIndex ? candidate.BodyIndex
                : Nothing;

            if (other != Nothing && (other == otherIndex || otherIndex == Anything) &&
                candidate.NormalImpulse > impulse)
            {
                hardest = i;
                impulse = candidate.NormalImpulse;
            }
        }

        if (hardest < 0)
        {
            contact = default;
            return false;
        }

        ref readonly var constraint = ref constraints[hardest];
        ref readonly var body = ref bodies[constraint.BodyIndex];
        var position = body.Pose.Position + constraint.Offset;
        var normal = constraint.Normal.Linear;
        var velocity = body.GetVelocityAt(constraint.Offset);

        if (constraint.ObstacleIndex != StaticWorld)
        {
            ref readonly var obstacle = ref bodies[constraint.ObstacleIndex];
            velocity -= obstacle.GetVelocityAt(position - obstacle.Pose.Position);
        }

        // The constraint is written from the view of its body.
        if (constraint.ObstacleIndex == bodyIndex)
        {
            normal = -normal;
            velocity = -velocity;
        }

        contact = new SurfaceContact(
            position,
            normal,
            velocity - normal * Vector3.Dot(velocity, normal),
            impulse,
            constraint.IsLoose,
            constraint.ObstacleIndex == bodyIndex ? constraint.BodyIndex : constraint.ObstacleIndex);

        return true;
    }

    private static void SolveNormal(Span<RigidBody> bodies, ref Constraint constraint, float timeStep, bool pushesOut)
    {
        // The slowest allowed speed along the normal.
        var targetSpeed = 0f;

        if (constraint.Separation > 0f)
        {
            targetSpeed = -constraint.Separation / timeStep;
        }
        else if (pushesOut)
        {
            targetSpeed = MathF.Min(-constraint.Separation * PushOutRate / timeStep, MaxPushOutSpeed);
        }

        var speed = GetSpeed(bodies, constraint, constraint.Normal);
        var impulse = (targetSpeed - speed) * constraint.Normal.EffectiveMass;

        // The sum may shrink again but never pull.
        var total = MathF.Max(constraint.NormalImpulse + impulse, 0f);
        Apply(bodies, constraint, constraint.Normal, total - constraint.NormalImpulse);
        constraint.NormalImpulse = total;
    }

    private static void SolveFriction(Span<RigidBody> bodies, ref Constraint constraint)
    {
        var total = constraint.FrictionImpulse - new Vector2(
            GetSpeed(bodies, constraint, constraint.Tangent1) * constraint.Tangent1.EffectiveMass,
            GetSpeed(bodies, constraint, constraint.Tangent2) * constraint.Tangent2.EffectiveMass);

        var limit = constraint.Friction * constraint.NormalImpulse;
        var length = total.Length();

        if (length > limit)
        {
            total *= limit / length;
        }

        var change = total - constraint.FrictionImpulse;
        Apply(bodies, constraint, constraint.Tangent1, change.X);
        Apply(bodies, constraint, constraint.Tangent2, change.Y);
        constraint.FrictionImpulse = total;
    }

    /// <returns>The speed of the body along the direction, relative to the obstacle.</returns>
    private static float GetSpeed(
        ReadOnlySpan<RigidBody> bodies,
        in Constraint constraint,
        in ImpulseDirection direction)
    {
        ref readonly var body = ref bodies[constraint.BodyIndex];
        var speed = Vector3.Dot(body.LinearVelocity, direction.Linear) +
                    Vector3.Dot(body.AngularVelocity, direction.BodyAngular);

        if (constraint.ObstacleIndex != StaticWorld)
        {
            ref readonly var obstacle = ref bodies[constraint.ObstacleIndex];
            speed -= Vector3.Dot(obstacle.LinearVelocity, direction.Linear) +
                     Vector3.Dot(obstacle.AngularVelocity, direction.ObstacleAngular);
        }

        return speed;
    }

    private static void Apply(
        Span<RigidBody> bodies,
        in Constraint constraint,
        in ImpulseDirection direction,
        float impulse)
    {
        ref var body = ref bodies[constraint.BodyIndex];
        body.LinearVelocity += direction.Linear * (impulse * body.InverseMass);
        body.AngularVelocity += direction.BodyResponse * impulse;

        if (constraint.ObstacleIndex != StaticWorld)
        {
            ref var obstacle = ref bodies[constraint.ObstacleIndex];
            obstacle.LinearVelocity -= direction.Linear * (impulse * obstacle.InverseMass);
            obstacle.AngularVelocity -= direction.ObstacleResponse * impulse;
        }
    }

    private static Vector3 GetPerpendicular(Vector3 normal)
    {
        var other = MathF.Abs(normal.X) < 0.5f ? Vector3.UnitX : Vector3.UnitY;
        return Vector3.Normalize(Vector3.Cross(normal, other));
    }

    /// <summary>
    /// A contact with everything that stays constant while solving, and the impulses applied so far. Uses fields,
    /// because the directions are completed in place.
    /// </summary>
    private struct Constraint
    {
        public int BodyIndex;
        public int ObstacleIndex;
        public Vector3 Offset;
        public bool IsLoose;
        public float Separation;
        public float Friction;
        public ImpulseDirection Normal;
        public ImpulseDirection Tangent1;
        public ImpulseDirection Tangent2;

        public float NormalImpulse;
        public Vector2 FrictionImpulse;
    }

    /// <summary>How an impulse at a contact point along one direction changes the velocities.</summary>
    private struct ImpulseDirection
    {
        public ImpulseDirection(in RigidBody body, Vector3 offset, Vector3 direction)
        {
            Linear = direction;
            BodyAngular = Vector3.Cross(offset, direction);
            BodyResponse = body.ApplyInverseInertia(BodyAngular);
            EffectiveMass = 1f / (body.InverseMass + Vector3.Dot(BodyAngular, BodyResponse));
        }

        public Vector3 Linear { get; }
        public Vector3 BodyAngular { get; }
        public Vector3 BodyResponse { get; }
        public Vector3 ObstacleAngular { get; private set; }
        public Vector3 ObstacleResponse { get; private set; }
        public float EffectiveMass { get; private set; }

        public void AddObstacle(in RigidBody obstacle, Vector3 offset)
        {
            ObstacleAngular = Vector3.Cross(offset, Linear);
            ObstacleResponse = obstacle.ApplyInverseInertia(ObstacleAngular);
            EffectiveMass = 1f / (1f / EffectiveMass + obstacle.InverseMass +
                                  Vector3.Dot(ObstacleAngular, ObstacleResponse));
        }
    }
}
