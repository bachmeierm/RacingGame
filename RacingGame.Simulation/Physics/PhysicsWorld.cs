using System.Numerics;

namespace RacingGame.Simulation.Physics;

/// <summary>
/// Moves rigid bodies through a static world of boxes, triangle meshes and a landscape above an endless
/// ground at height 0.
/// </summary>
public sealed class PhysicsWorld
{
    /// <summary>The length of a step in seconds.</summary>
    public const float TimeStep = 1f / 240f;

    private const int MaxContacts = 4096;
    private const int MaxContactsPerPair = 8;
    private const int MaxContactsPerSurface = 64;
    private const int SolverIterations = 10;
    private const int RelaxIterations = 4;

    // Finds contacts a little early, so that resting bodies keep theirs.
    private const float ContactMargin = 0.01f;

    /// <summary>The acceleration of falling bodies in m/s².</summary>
    internal static readonly Vector3 Gravity = new(0f, -9.81f, 0f);

    private readonly StaticBox[] staticBoxes;
    private readonly TriangleMesh[] staticMeshes;
    private readonly HeightField? terrain;
    private readonly RigidBody[] bodies;
    private readonly Pose[] previousPoses;
    private readonly ContactSolver solver = new(MaxContacts);

    /// <param name="staticBoxes">The immovable obstacles.</param>
    /// <param name="bodies">The bodies in their initial state. Their index identifies them from now on.</param>
    /// <param name="staticMeshes">The immovable surfaces.</param>
    /// <param name="terrain">The landscape, if there is one.</param>
    public PhysicsWorld(
        ReadOnlySpan<StaticBox> staticBoxes,
        ReadOnlySpan<RigidBody> bodies,
        ReadOnlySpan<TriangleMesh> staticMeshes = default,
        HeightField? terrain = null)
    {
        this.staticBoxes = staticBoxes.ToArray();
        this.staticMeshes = staticMeshes.ToArray();
        this.terrain = terrain;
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
            previousPoses[i] = bodies[i].Pose;
            bodies[i].LinearVelocity += Gravity * TimeStep;
        }

        FindContacts();
        solver.Solve(bodies, SolverIterations, TimeStep, pushesOut: true);

        foreach (ref var body in bodies.AsSpan())
        {
            body.Move(TimeStep);
        }

        solver.Solve(bodies, RelaxIterations, TimeStep, pushesOut: false);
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

        var center = origin + direction * (maxDistance / 2f);
        var halfSize = Vector3.Abs(direction) * (maxDistance / 2f);

        foreach (var mesh in staticMeshes)
        {
            hasHit |= TryHitCloser(mesh.FindNear(center, halfSize), center - origin, direction, ref closest);
        }

        if (terrain != null)
        {
            hasHit |= TryHitCloser(terrain.FindNear(center, halfSize), center - origin, direction, ref closest);
        }

        return hasHit;
    }

    /// <returns>True if the body touched the static world or another body in the last step.</returns>
    internal bool HasContact(int index) => solver.HasContact(index);

    /// <summary>Gives access to a body to apply impulses.</summary>
    internal ref RigidBody GetBody(int index) => ref bodies[index];

    /// <param name="query">The triangles near the ray.</param>
    /// <param name="queryCenter">The center of the query relative to the origin of the ray.</param>
    /// <param name="direction">The direction of the ray.</param>
    /// <param name="closest">The closest hit so far.</param>
    /// <returns>True if one of the triangles is closer.</returns>
    private static bool TryHitCloser<TQuery>(TQuery query, Vector3 queryCenter, Vector3 direction, ref RayHit closest)
        where TQuery : ITriangleQuery, allows ref struct
    {
        var hasHit = false;

        while (query.TryGetNext(out var triangle))
        {
            if (RayCollision.TryHitTriangle(triangle.Move(queryCenter), direction, out var hit) &&
                hit.Distance <= closest.Distance)
            {
                closest = hit;
                hasHit = true;
            }
        }

        return hasHit;
    }

    private void FindContacts()
    {
        solver.Clear();

        for (var i = 0; i < bodies.Length; i++)
        {
            FindStaticContacts(i);

            for (var j = 0; j < i; j++)
            {
                FindContactsBetween(i, j);
            }
        }
    }

    private void FindStaticContacts(int bodyIndex)
    {
        ref readonly var body = ref bodies[bodyIndex];
        var radius = body.HalfSize.Length();
        var margin = ContactMargin + GetMaxMovement(body);

        Span<Contact> storage = stackalloc Contact[MaxContactsPerPair];
        var groundContacts = new ContactList(storage);
        GroundCollision.Collide(body, margin, ref groundContacts);
        solver.Add(bodies, bodyIndex, ContactSolver.StaticWorld, storage[..groundContacts.Count]);

        var bodyBox = new OrientedBox(Vector3.Zero, body.Pose.Orientation, body.HalfSize);

        foreach (ref readonly var box in staticBoxes.AsSpan())
        {
            var center = box.Pose.Position - body.Pose.Position;

            if (IsWithinReach(center, box, radius + margin))
            {
                var obstacle = new OrientedBox(center, box.Pose.Orientation, box.HalfSize);
                var contacts = new ContactList(storage);
                BoxCollision.Collide(bodyBox, obstacle, margin, ref contacts);
                solver.Add(bodies, bodyIndex, ContactSolver.StaticWorld, storage[..contacts.Count]);
            }
        }

        var extent = new Vector3(
            bodyBox.ProjectOnto(Vector3.UnitX), bodyBox.ProjectOnto(Vector3.UnitY), bodyBox.ProjectOnto(Vector3.UnitZ));
        var reach = extent + new Vector3(margin);

        foreach (var mesh in staticMeshes)
        {
            FindSurfaceContacts(bodyIndex, bodyBox, mesh.FindNear(body.Pose.Position, reach), margin);
        }

        if (terrain != null)
        {
            FindSurfaceContacts(bodyIndex, bodyBox, terrain.FindNear(body.Pose.Position, reach), margin);
        }
    }

    private void FindSurfaceContacts<TQuery>(int bodyIndex, in OrientedBox bodyBox, TQuery query, float margin)
        where TQuery : ITriangleQuery, allows ref struct
    {
        Span<Contact> storage = stackalloc Contact[MaxContactsPerSurface];
        var contacts = new ContactList(storage);

        while (query.TryGetNext(out var triangle))
        {
            TriangleCollision.Collide(bodyBox, triangle, margin, ref contacts);
        }

        solver.Add(bodies, bodyIndex, ContactSolver.StaticWorld, storage[..contacts.Count]);
    }

    private void FindContactsBetween(int bodyIndex, int obstacleIndex)
    {
        ref readonly var body = ref bodies[bodyIndex];
        ref readonly var obstacle = ref bodies[obstacleIndex];

        var center = obstacle.Pose.Position - body.Pose.Position;
        var margin = ContactMargin + GetMaxMovement(body) + GetMaxMovement(obstacle);
        var reach = body.HalfSize.Length() + obstacle.HalfSize.Length() + margin;

        if (center.LengthSquared() > reach * reach)
        {
            return;
        }

        Span<Contact> storage = stackalloc Contact[MaxContactsPerPair];
        var contacts = new ContactList(storage);
        var bodyBox = new OrientedBox(Vector3.Zero, body.Pose.Orientation, body.HalfSize);
        var obstacleBox = new OrientedBox(center, obstacle.Pose.Orientation, obstacle.HalfSize);

        BoxCollision.Collide(bodyBox, obstacleBox, margin, ref contacts);
        solver.Add(bodies, bodyIndex, obstacleIndex, storage[..contacts.Count]);
    }

    /// <returns>The farthest that any point of the body can move in one step.</returns>
    private static float GetMaxMovement(in RigidBody body) =>
        (body.LinearVelocity.Length() + body.AngularVelocity.Length() * body.HalfSize.Length()) * TimeStep;

    /// <summary>A cheap test that sorts out most boxes.</summary>
    /// <returns>True if the box comes closer to the origin than the given distance.</returns>
    private static bool IsWithinReach(Vector3 center, in StaticBox box, float distance)
    {
        var origin = Vector3.Transform(-center, Quaternion.Conjugate(box.Pose.Orientation));
        var closest = Vector3.Clamp(origin, -box.HalfSize, box.HalfSize);

        return Vector3.DistanceSquared(origin, closest) <= distance * distance;
    }
}
