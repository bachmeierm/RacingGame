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

    internal const int MaxContactsPerPair = 8;

    private const int MaxContacts = 4096;
    private const int MaxContactsPerSurface = 64;
    private const int MaxBreaksPerStep = 32;
    private const int SolverIterations = 10;
    private const int RelaxIterations = 4;

    // Without its neighbor, a piece only withstands this share of the speed. Otherwise a car that has already broken
    // through would get stuck at the next piece, because every piece slows it down.
    private const float WeakenedShare = 0.5f;

    // Finds contacts a little early, so that resting bodies keep theirs.
    private const float ContactMargin = 0.01f;

    // Long rays look for triangles in pieces of this length in meters. They overlap by the margin above.
    private const float RaySectionLength = 16f;

    /// <summary>The acceleration of falling bodies in m/s².</summary>
    internal static readonly Vector3 Gravity = new(0f, -9.81f, 0f);

    private readonly StaticBox[] staticBoxes;
    private readonly TriangleMesh[] staticMeshes;
    private readonly HeightField? terrain;
    private readonly TriangleMesh? breakableMesh;
    private readonly int permanentBodyCount;
    private readonly RigidBody[] bodies;
    private readonly Pose[] previousPoses;
    private readonly ContactSolver solver = new(MaxContacts);
    private readonly BarrierBreak[] breaks = new BarrierBreak[MaxBreaksPerStep];
    private int bodyCount;
    private int breakCount;

    /// <param name="staticBoxes">The immovable obstacles.</param>
    /// <param name="bodies">The bodies in their initial state. Their index identifies them from now on.</param>
    /// <param name="staticMeshes">The immovable surfaces. Only one of them can have breakable pieces.</param>
    /// <param name="terrain">The landscape, if there is one.</param>
    /// <param name="maxAddedBodies">How many bodies can be added later.</param>
    public PhysicsWorld(
        ReadOnlySpan<StaticBox> staticBoxes,
        ReadOnlySpan<RigidBody> bodies,
        ReadOnlySpan<TriangleMesh> staticMeshes = default,
        HeightField? terrain = null,
        int maxAddedBodies = 0)
    {
        this.staticBoxes = staticBoxes.ToArray();
        this.staticMeshes = staticMeshes.ToArray();
        this.terrain = terrain;
        breakableMesh = this.staticMeshes.SingleOrDefault(mesh => mesh.HasPieces);
        permanentBodyCount = bodies.Length;
        bodyCount = bodies.Length;
        this.bodies = new RigidBody[bodies.Length + maxAddedBodies];
        bodies.CopyTo(this.bodies);
        previousPoses = new Pose[this.bodies.Length];

        for (var i = 0; i < bodies.Length; i++)
        {
            previousPoses[i] = bodies[i].Pose;
        }
    }

    /// <summary>The initial bodies, followed by the added ones.</summary>
    public ReadOnlySpan<RigidBody> Bodies => bodies.AsSpan(0, bodyCount);

    /// <summary>The pieces that broke in the last step.</summary>
    public ReadOnlySpan<BarrierBreak> Breaks => breaks.AsSpan(0, breakCount);

    /// <summary>What breakable pieces withstand. Without a value, they never break.</summary>
    public BarrierSettings? BarrierSettings { get; set; }

    /// <summary>Replaces the state of a body without a visible movement in between.</summary>
    public void ResetBody(int index, in RigidBody body)
    {
        bodies[index] = body;
        previousPoses[index] = body.Pose;
    }

    /// <summary>
    /// Adds a body behind the others. Added bodies touch everything except each other, which keeps many of them cheap.
    /// </summary>
    public void AddBody(in RigidBody body)
    {
        if (bodyCount == bodies.Length)
        {
            throw new InvalidOperationException(
                $"The world has more than {bodies.Length - permanentBodyCount} added bodies.");
        }

        ResetBody(bodyCount++, body);
    }

    /// <summary>Removes added bodies.</summary>
    /// <param name="index">The first body to remove. All bodies behind it disappear too.</param>
    public void RemoveBodiesFrom(int index)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, permanentBodyCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, bodyCount);
        bodyCount = index;

        // Contacts refer to bodies by their index.
        solver.Clear();
    }

    public bool IsBroken(int piece) => breakableMesh != null && breakableMesh.IsBroken(piece);

    /// <summary>Puts all broken pieces back.</summary>
    public void RestorePieces() => breakableMesh?.RestorePieces();

    /// <param name="index">The index of the body.</param>
    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedPose(int index, float amount) =>
        Pose.Interpolate(previousPoses[index], bodies[index].Pose, amount);

    /// <summary>Advances the world by <see cref="TimeStep"/>.</summary>
    public void Step()
    {
        breakCount = 0;

        for (var i = 0; i < bodyCount; i++)
        {
            previousPoses[i] = bodies[i].Pose;

            if (!bodies[i].IsDisabled)
            {
                bodies[i].LinearVelocity += Gravity * TimeStep;
            }
        }

        FindContacts();
        solver.Solve(bodies, SolverIterations, TimeStep, pushesOut: true);

        foreach (ref var body in bodies.AsSpan(0, bodyCount))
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

        // The box around a long, diagonal ray would contain whole blocks of the city.
        for (var start = 0f; start < closest.Distance; start += RaySectionLength)
        {
            var halfLength = MathF.Min(RaySectionLength, maxDistance - start) / 2f;
            var center = origin + direction * (start + halfLength);
            var halfSize = Vector3.Abs(direction) * halfLength + new Vector3(ContactMargin);

            foreach (var mesh in staticMeshes)
            {
                if (mesh.IsSolid && mesh.BlocksRays)
                {
                    hasHit |= TryHitCloser(mesh.FindNear(center, halfSize), center - origin, direction, ref closest);
                }
            }

            if (terrain != null)
            {
                hasHit |= TryHitCloser(terrain.FindNear(center, halfSize), center - origin, direction, ref closest);
            }
        }

        return hasHit;
    }

    /// <returns>True if the body touched the static world or another body in the last step.</returns>
    internal bool HasContact(int index) => solver.HasContact(index);

    /// <summary>Finds the contact that pushed hardest against a body in the last step.</summary>
    /// <param name="index">The body.</param>
    /// <param name="otherIndex">What it has to touch, one of the constants of the solver or another body.</param>
    /// <param name="contact">Receives the contact.</param>
    internal bool TryGetHardestContact(int index, int otherIndex, out SurfaceContact contact) =>
        solver.TryGetHardestContact(bodies, index, otherIndex, out contact);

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

        for (var i = 0; i < bodyCount; i++)
        {
            if (bodies[i].IsDisabled)
            {
                continue;
            }

            FindStaticContacts(i);

            for (var j = 0; j < Math.Min(i, permanentBodyCount); j++)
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
            if (!mesh.IsSolid)
            {
                continue;
            }

            var isBreakable = mesh == breakableMesh && body.BreaksBarriers;
            FindSurfaceContacts(bodyIndex, bodyBox, mesh.FindNear(body.Pose.Position, reach), margin, isBreakable);
        }

        if (terrain != null)
        {
            FindSurfaceContacts(bodyIndex, bodyBox, terrain.FindNear(body.Pose.Position, reach), margin, false);
        }
    }

    /// <param name="bodyIndex">The index of the body.</param>
    /// <param name="bodyBox">The body relative to its center.</param>
    /// <param name="query">The triangles near the body.</param>
    /// <param name="margin">The largest separation that still creates a contact.</param>
    /// <param name="canBreak">True if the body can break pieces of the surface.</param>
    private void FindSurfaceContacts<TQuery>(
        int bodyIndex,
        in OrientedBox bodyBox,
        TQuery query,
        float margin,
        bool canBreak)
        where TQuery : ITriangleQuery, allows ref struct
    {
        Span<Contact> storage = stackalloc Contact[MaxContactsPerSurface];
        var contacts = new ContactList(storage);

        while (query.TryGetNext(out var triangle))
        {
            TriangleCollision.Collide(bodyBox, triangle, margin, ref contacts);
        }

        var count = canBreak ? BreakPieces(bodyIndex, storage[..contacts.Count]) : contacts.Count;
        solver.Add(bodies, bodyIndex, ContactSolver.StaticWorld, storage[..count]);
    }

    /// <summary>
    /// Breaks the pieces that the body hits too fast. This happens before solving the contacts, so an intact piece
    /// stops the body and a broken one does not.
    /// </summary>
    /// <param name="bodyIndex">The index of the body.</param>
    /// <param name="contacts">The contacts with the breakable mesh. Those with broken pieces are removed.</param>
    /// <returns>The number of remaining contacts.</returns>
    private int BreakPieces(int bodyIndex, Span<Contact> contacts)
    {
        ref var body = ref bodies[bodyIndex];

        foreach (ref readonly var contact in contacts)
        {
            if (contact.Piece != Triangle.NoPiece &&
                !breakableMesh!.IsBroken(contact.Piece) &&
                IsTooFast(body, contact))
            {
                BreakPiece(bodyIndex, ref body, contact);
            }
        }

        var count = 0;

        foreach (ref readonly var contact in contacts)
        {
            if (contact.Piece == Triangle.NoPiece || !breakableMesh!.IsBroken(contact.Piece))
            {
                contacts[count++] = contact;
            }
        }

        return count;
    }

    private bool IsTooFast(in RigidBody body, in Contact contact)
    {
        if (BarrierSettings == null)
        {
            return false;
        }

        // The center decides, because the end of a car that only swings around moves fast without much force.
        var speed = -Vector3.Dot(body.LinearVelocity, contact.Normal);
        var limit = BarrierSettings.GuardrailBreakSpeedKmh / 3.6f;

        if (breakableMesh!.HasBrokenNeighbor(contact.Piece))
        {
            limit *= WeakenedShare;
        }

        var touchesInThisStep =
            -Vector3.Dot(body.GetVelocityAt(contact.Offset), contact.Normal) * TimeStep >= contact.Separation;

        return speed > limit && touchesInThisStep;
    }

    private void BreakPiece(int bodyIndex, ref RigidBody body, in Contact contact)
    {
        if (breakCount == breaks.Length)
        {
            throw new InvalidOperationException($"More than {breaks.Length} pieces broke in one step.");
        }

        breakableMesh!.Break(contact.Piece);
        breaks[breakCount++] = new BarrierBreak(
            contact.Piece, bodyIndex, body.Pose.Position + contact.Offset, body.LinearVelocity);

        // Acts at the contact, so that the impact also turns the body around.
        var impulse = body.LinearVelocity * (-BarrierSettings!.GuardrailSpeedLoss / body.InverseMass);
        body.ApplyImpulse(impulse, contact.Offset);
    }

    private void FindContactsBetween(int bodyIndex, int obstacleIndex)
    {
        ref readonly var body = ref bodies[bodyIndex];
        ref readonly var obstacle = ref bodies[obstacleIndex];

        if (obstacle.IsDisabled)
        {
            return;
        }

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
