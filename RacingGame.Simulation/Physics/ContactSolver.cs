using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// Finds the impulses that keep a body out of the static world, with friction and without bouncing. Bodies only touch
/// static objects, so each one is solved on its own.
/// </summary>
/// <remarks>
/// Repeatedly corrects one contact after the other (sequential impulses). A contact that is still apart only limits
/// the approach to its separation per step, which stops fast bodies before they pass through a wall.
/// </remarks>
internal ref struct ContactSolver
{
    // The share of the penetration that is resolved per step, and the speed limit for it in m/s.
    private const float PushOutRate = 0.2f;
    private const float MaxPushOutSpeed = 3f;

    private readonly Span<Constraint> constraints;
    private readonly float inverseMass;
    private readonly float friction;
    private readonly float inverseTimeStep;

    private Vector3 linearVelocity;
    private Vector3 angularVelocity;

    /// <param name="body">The body to solve.</param>
    /// <param name="contacts">The contacts of the body.</param>
    /// <param name="storage">Working memory with at least the size of the contacts.</param>
    /// <param name="timeStep">The length of the step in seconds.</param>
    public ContactSolver(
        in RigidBody body,
        ReadOnlySpan<Contact> contacts,
        Span<Constraint> storage,
        float timeStep)
    {
        constraints = storage[..contacts.Length];
        inverseMass = body.InverseMass;
        friction = body.Friction;
        inverseTimeStep = 1f / timeStep;
        linearVelocity = body.LinearVelocity;
        angularVelocity = body.AngularVelocity;

        for (var i = 0; i < contacts.Length; i++)
        {
            var contact = contacts[i];
            var tangent1 = GetPerpendicular(contact.Normal);
            var tangent2 = Vector3.Cross(contact.Normal, tangent1);

            constraints[i] = new Constraint
            {
                Separation = contact.Separation,
                Normal = new ImpulseDirection(body, contact.Offset, contact.Normal),
                Tangent1 = new ImpulseDirection(body, contact.Offset, tangent1),
                Tangent2 = new ImpulseDirection(body, contact.Offset, tangent2)
            };
        }
    }

    /// <param name="iterations">More iterations are more accurate.</param>
    /// <param name="pushesOut">
    /// Adds velocity that resolves penetration. It has to be removed after moving the body by solving again without it,
    /// otherwise the body would gain energy.
    /// </param>
    public void Solve(int iterations, bool pushesOut)
    {
        for (var iteration = 0; iteration < iterations; iteration++)
        {
            foreach (ref var constraint in constraints)
            {
                SolveNormal(ref constraint, pushesOut);
                SolveFriction(ref constraint);
            }
        }
    }

    public readonly void StoreVelocity(ref RigidBody body)
    {
        body.LinearVelocity = linearVelocity;
        body.AngularVelocity = angularVelocity;
    }

    private void SolveNormal(ref Constraint constraint, bool pushesOut)
    {
        // The slowest allowed speed along the normal.
        var targetSpeed = 0f;

        if (constraint.Separation > 0f)
        {
            targetSpeed = -constraint.Separation * inverseTimeStep;
        }
        else if (pushesOut)
        {
            targetSpeed = MathF.Min(-constraint.Separation * PushOutRate * inverseTimeStep, MaxPushOutSpeed);
        }

        var impulse = (targetSpeed - GetSpeed(constraint.Normal)) * constraint.Normal.EffectiveMass;

        // The sum may shrink again but never pull.
        var total = MathF.Max(constraint.NormalImpulse + impulse, 0f);
        Apply(constraint.Normal, total - constraint.NormalImpulse);
        constraint.NormalImpulse = total;
    }

    private void SolveFriction(ref Constraint constraint)
    {
        var total = constraint.FrictionImpulse - new Vector2(
            GetSpeed(constraint.Tangent1) * constraint.Tangent1.EffectiveMass,
            GetSpeed(constraint.Tangent2) * constraint.Tangent2.EffectiveMass);

        var limit = friction * constraint.NormalImpulse;
        var length = total.Length();

        if (length > limit)
        {
            total *= limit / length;
        }

        var change = total - constraint.FrictionImpulse;
        Apply(constraint.Tangent1, change.X);
        Apply(constraint.Tangent2, change.Y);
        constraint.FrictionImpulse = total;
    }

    private readonly float GetSpeed(in ImpulseDirection direction) =>
        Vector3.Dot(linearVelocity, direction.Linear) + Vector3.Dot(angularVelocity, direction.Angular);

    private void Apply(in ImpulseDirection direction, float impulse)
    {
        linearVelocity += direction.Linear * (impulse * inverseMass);
        angularVelocity += direction.AngularResponse * impulse;
    }

    private static Vector3 GetPerpendicular(Vector3 normal)
    {
        var other = MathF.Abs(normal.X) < 0.5f ? Vector3.UnitX : Vector3.UnitY;
        return Vector3.Normalize(Vector3.Cross(normal, other));
    }

    /// <summary>A contact with everything that stays constant while solving, and the impulses applied so far.</summary>
    internal struct Constraint
    {
        public required float Separation { get; init; }
        public required ImpulseDirection Normal { get; init; }
        public required ImpulseDirection Tangent1 { get; init; }
        public required ImpulseDirection Tangent2 { get; init; }

        public float NormalImpulse { get; set; }
        public Vector2 FrictionImpulse { get; set; }
    }

    /// <summary>How an impulse at a contact point along one direction changes the velocity of the body.</summary>
    internal readonly struct ImpulseDirection
    {
        public ImpulseDirection(in RigidBody body, Vector3 offset, Vector3 direction)
        {
            Linear = direction;
            Angular = Vector3.Cross(offset, direction);
            AngularResponse = body.ApplyInverseInertia(Angular);
            EffectiveMass = 1f / (body.InverseMass + Vector3.Dot(Angular, AngularResponse));
        }

        public Vector3 Linear { get; }
        public Vector3 Angular { get; }
        public Vector3 AngularResponse { get; }
        public float EffectiveMass { get; }
    }
}
