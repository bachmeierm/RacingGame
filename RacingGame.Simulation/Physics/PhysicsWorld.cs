using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// Moves rigid bodies through a static world of boxes above an endless ground at height 0. Bodies do not collide with
/// each other.
/// </summary>
public sealed class PhysicsWorld
{
    /// <summary>The length of a step in seconds.</summary>
    public const float TimeStep = 1f / 240f;

    private const int MaxContactsPerBody = 64;
    private const int SolverIterations = 10;
    private const int RelaxIterations = 4;

    // Finds contacts a little early, so that resting bodies keep theirs.
    private const float ContactMargin = 0.01f;

    private static readonly Vector3 Gravity = new(0f, -9.81f, 0f);

    private readonly StaticBox[] staticBoxes;
    private readonly RigidBody[] bodies;
    private readonly Pose[] previousPoses;
    private readonly Contact[] contacts = new Contact[MaxContactsPerBody];
    private readonly ContactSolver.Constraint[] constraints = new ContactSolver.Constraint[MaxContactsPerBody];

    /// <param name="staticBoxes">The immovable obstacles.</param>
    /// <param name="bodies">The bodies in their initial state. Their index identifies them from now on.</param>
    public PhysicsWorld(ReadOnlySpan<StaticBox> staticBoxes, ReadOnlySpan<RigidBody> bodies)
    {
        this.staticBoxes = staticBoxes.ToArray();
        this.bodies = bodies.ToArray();
        previousPoses = new Pose[bodies.Length];

        for (var i = 0; i < bodies.Length; i++)
        {
            previousPoses[i] = bodies[i].Pose;
        }
    }

    public ReadOnlySpan<RigidBody> Bodies => bodies;

    /// <summary>Replaces the state of a body without a visible movement in between.</summary>
    public void ResetBody(int index, in RigidBody body)
    {
        bodies[index] = body;
        previousPoses[index] = body.Pose;
    }

    /// <param name="index">The index of the body.</param>
    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedPose(int index, float amount) =>
        Pose.Interpolate(previousPoses[index], bodies[index].Pose, amount);

    /// <summary>Advances the world by <see cref="TimeStep"/>.</summary>
    public void Step()
    {
        for (var i = 0; i < bodies.Length; i++)
        {
            ref var body = ref bodies[i];
            previousPoses[i] = body.Pose;

            body.LinearVelocity += Gravity * TimeStep;
            var contactCount = FindContacts(body);

            var solver = new ContactSolver(body, contacts.AsSpan(0, contactCount), constraints, TimeStep);
            solver.Solve(SolverIterations, pushesOut: true);
            solver.StoreVelocity(ref body);
            body.Move(TimeStep);

            solver.Solve(RelaxIterations, pushesOut: false);
            solver.StoreVelocity(ref body);
        }
    }

    /// <summary>Finds the closest surface of the static world on a ray.</summary>
    /// <param name="origin">The start of the ray.</param>
    /// <param name="direction">The normalized direction.</param>
    /// <param name="maxDistance">The length of the ray.</param>
    /// <param name="closest">The hit, only valid if there is one.</param>
    public bool TryCastRay(WorldPosition origin, Vector3 direction, float maxDistance, out RayHit closest)
    {
        closest = new RayHit(maxDistance, Vector3.Zero);
        var hasHit = false;

        if (RayCollision.TryHitGround((float)origin.Y, direction, out var hit) && hit.Distance <= closest.Distance)
        {
            closest = hit;
            hasHit = true;
        }

        foreach (ref readonly var box in staticBoxes.AsSpan())
        {
            var boxToOrigin = origin - box.Pose.Position;

            if (RayCollision.TryHitBox(boxToOrigin, direction, box.Pose.Orientation, box.HalfSize, out hit) &&
                hit.Distance <= closest.Distance)
            {
                closest = hit;
                hasHit = true;
            }
        }

        return hasHit;
    }

    /// <summary>Gives access to a body to apply impulses.</summary>
    internal ref RigidBody GetBody(int index) => ref bodies[index];

    private int FindContacts(in RigidBody body)
    {
        // The farthest that any point of the body can move in this step.
        var radius = body.HalfSize.Length();
        var margin = ContactMargin + (body.LinearVelocity.Length() + body.AngularVelocity.Length() * radius) * TimeStep;

        var list = new ContactList(contacts);
        GroundCollision.Collide(body, margin, ref list);

        var bodyBox = new OrientedBox(Vector3.Zero, body.Pose.Orientation, body.HalfSize);

        foreach (ref readonly var box in staticBoxes.AsSpan())
        {
            var center = box.Pose.Position - body.Pose.Position;

            if (IsWithinReach(center, box, radius + margin))
            {
                var obstacle = new OrientedBox(center, box.Pose.Orientation, box.HalfSize);
                BoxCollision.Collide(bodyBox, obstacle, margin, ref list);
            }
        }

        return list.Count;
    }

    /// <summary>A cheap test that sorts out most boxes.</summary>
    /// <returns>True if the box comes closer to the origin than the given distance.</returns>
    private static bool IsWithinReach(Vector3 center, in StaticBox box, float distance)
    {
        var origin = Vector3.Transform(-center, Quaternion.Conjugate(box.Pose.Orientation));
        var closest = Vector3.Clamp(origin, -box.HalfSize, box.HalfSize);

        return Vector3.DistanceSquared(origin, closest) <= distance * distance;
    }
}
