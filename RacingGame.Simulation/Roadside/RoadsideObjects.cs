using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roadside;

/// <summary>
/// The objects beside a road. They are no part of the physics until a vehicle touches them and turns them into
/// fragments, so any number of them costs next to nothing.
/// </summary>
internal sealed class RoadsideObjects
{
    private const float Friction = 0.6f;

    // Relative to the speed of the vehicle. The object must leave faster than the vehicle follows, otherwise it would
    // get under the wheels.
    private const float SpeedFactor = 1.15f;
    private const float RiseFactor = 0.14f;

    // Large ones have to get out of the view of the driver.
    private const float FrameRiseFactor = 0.3f;

    // No object is larger than this, measured from its center in meters.
    private const float MaxRadius = 3f;

    // Objects this far away from the player are put up again. Nobody can see that.
    private const float RestoreDistance = 400f;

    // How fast the foot of the object turns ahead of its center, as a share of the speed.
    private const float FootSpeedFactor = 0.35f;

    // The head of a lamp only gets a part of the speed, because the pole is hit far below. It turns in rad/s.
    private const float HeadMass = 6f;
    private const float HeadSpeedFactor = 0.3f;
    private const float HeadSpin = 1.5f;

    private readonly PhysicsWorld physics;
    private readonly FragmentPool fragments;
    private readonly StandingObject[] objects;
    private readonly bool[] areKnockedOver;
    private readonly KnockOver[] knockOvers;
    private readonly RoadsideCells cells;

    // The police moves them around, so they are in no cell.
    private readonly int[] barriers;

    private int knockOverCount;
    private int nextToRestore;

    /// <param name="physics">The world with the vehicles.</param>
    /// <param name="fragments">Receives the objects that were knocked over.</param>
    /// <param name="objects">The objects in their initial places.</param>
    public RoadsideObjects(PhysicsWorld physics, FragmentPool fragments, ReadOnlySpan<StandingObject> objects)
    {
        this.physics = physics;
        this.fragments = fragments;
        this.objects = objects.ToArray();
        areKnockedOver = new bool[objects.Length];
        knockOvers = new KnockOver[objects.Length];

        for (var i = 0; i < objects.Length; i++)
        {
            // Nobody has put them up yet.
            areKnockedOver[i] = objects[i].Kind == RoadsideKind.PoliceBarrier;
        }

        var all = this.objects;
        barriers = [.. Enumerable.Range(0, all.Length).Where(i => all[i].Kind == RoadsideKind.PoliceBarrier)];
        cells = new RoadsideCells(all, [.. Enumerable.Range(0, all.Length).Where(IsFixed)]);

        bool IsFixed(int index) => all[index].Kind != RoadsideKind.PoliceBarrier;
    }

    public ReadOnlySpan<StandingObject> Objects => objects;

    /// <summary>What was knocked over in the last step.</summary>
    public ReadOnlySpan<KnockOver> KnockOvers => knockOvers.AsSpan(0, knockOverCount);

    public bool IsKnockedOver(int index) => areKnockedOver[index];

    /// <summary>Puts up everything that belongs to the road. Barriers of the police stay as they are.</summary>
    public void Restore()
    {
        for (var i = 0; i < objects.Length; i++)
        {
            areKnockedOver[i] &= objects[i].Kind == RoadsideKind.PoliceBarrier;
        }
    }

    /// <summary>
    /// Puts one object up again if it is far away. Looks at another one each time, so all of them get their turn.
    /// </summary>
    /// <param name="player">Who could see it.</param>
    public void RestoreDistant(WorldPosition player)
    {
        if (objects.Length == 0)
        {
            return;
        }

        nextToRestore = (nextToRestore + 1) % objects.Length;
        ref readonly var item = ref objects[nextToRestore];

        if (areKnockedOver[nextToRestore] && item.Kind != RoadsideKind.PoliceBarrier &&
            (item.Pose.Position - player).LengthSquared() > RestoreDistance * RestoreDistance)
        {
            areKnockedOver[nextToRestore] = false;
            fragments.Remove(new Fragment(FragmentKind.RoadsideObject, nextToRestore));

            if (LampHead.Exists(item.Kind))
            {
                fragments.Remove(new Fragment(FragmentKind.LampHead, nextToRestore));
            }
        }
    }

    /// <summary>Puts an object of the police somewhere else, no matter whether it was knocked over.</summary>
    public void Place(int index, in Pose pose)
    {
        objects[index] = objects[index] with { Pose = pose };
        areKnockedOver[index] = false;
    }

    /// <summary>Takes an object out of the world.</summary>
    public void Remove(int index)
    {
        areKnockedOver[index] = true;
    }

    /// <summary>Turns an object into a fragment without a vehicle that touches it.</summary>
    /// <param name="index">An object that was not knocked over.</param>
    /// <param name="velocity">How it starts to move in m/s.</param>
    public void Drop(int index, Vector3 velocity)
    {
        ref readonly var target = ref objects[index];
        areKnockedOver[index] = true;
        fragments.Add(
            new Fragment(FragmentKind.RoadsideObject, index),
            new RigidBody(target.Pose, target.HalfSize, GetMass(target.Kind), Friction) { LinearVelocity = velocity });
    }

    /// <summary>Knocks over everything that a vehicle touches. Must be called before the step of the physics.</summary>
    /// <param name="vehicleCount">The number of vehicles, which are the first bodies of the world.</param>
    public void Step(int vehicleCount)
    {
        knockOverCount = 0;

        for (var vehicle = 0; vehicle < vehicleCount; vehicle++)
        {
            ref readonly var body = ref physics.GetBody(vehicle);

            if (body.IsDisabled)
            {
                continue;
            }

            var range = cells.GetRange(body.Pose.Position, body.HalfSize.Length() + MaxRadius);

            for (var row = range.FirstRow; row <= range.LastRow; row++)
            {
                KnockOver(cells.GetObjects(row, range), vehicle);
            }

            KnockOver(barriers, vehicle);
        }
    }

    /// <summary>Knocks over those of the objects that the vehicle touches.</summary>
    private void KnockOver(ReadOnlySpan<int> indices, int vehicle)
    {
        foreach (var index in indices)
        {
            if (!areKnockedOver[index] && Touches(physics.GetBody(vehicle), objects[index], out var offset))
            {
                KnockOver(index, vehicle, offset);
            }
        }
    }

    private static float GetMass(RoadsideKind kind) => kind switch
    {
        RoadsideKind.ShelterFrame => 45f,
        RoadsideKind.Lantern => 40f,
        RoadsideKind.ShelterWall or RoadsideKind.StallFrame or RoadsideKind.StallTable or
            RoadsideKind.Planter => 25f,
        RoadsideKind.Bench or RoadsideKind.Hydrant or RoadsideKind.TrashCan => 20f,
        RoadsideKind.GatePlank => 4f,
        RoadsideKind.BreakerPost => 40f,
        RoadsideKind.CityLantern or RoadsideKind.SmallTree => 45f,
        RoadsideKind.StreetLamp or RoadsideKind.HarborLamp or RoadsideKind.TrafficLight => 50f,
        RoadsideKind.BreakerRack or RoadsideKind.BreakerPipe => 60f,
        _ => 12f
    };

    /// <param name="vehicle">The body of the vehicle.</param>
    /// <param name="target">The object.</param>
    /// <param name="offset">Where they touch, relative to the center of the vehicle.</param>
    private static bool Touches(in RigidBody vehicle, in StandingObject target, out Vector3 offset)
    {
        var center = target.Pose.Position - vehicle.Pose.Position;
        var reach = vehicle.HalfSize.Length() + target.HalfSize.Length();
        offset = Vector3.Zero;

        if (center.LengthSquared() > reach * reach)
        {
            return false;
        }

        Span<Contact> storage = stackalloc Contact[PhysicsWorld.MaxContactsPerPair];
        var contacts = new ContactList(storage);
        BoxCollision.Collide(
            new OrientedBox(Vector3.Zero, vehicle.Pose.Orientation, vehicle.HalfSize),
            new OrientedBox(center, target.Pose.Orientation, target.HalfSize),
            margin: 0f,
            ref contacts);

        if (contacts.Count == 0)
        {
            return false;
        }

        offset = storage[0].Offset;
        return true;
    }

    private static float GetRiseFactor(RoadsideKind kind) =>
        kind is RoadsideKind.ShelterFrame or RoadsideKind.StallFrame ? FrameRiseFactor : RiseFactor;

    private void KnockOver(int index, int vehicleIndex, Vector3 offset)
    {
        ref var vehicle = ref physics.GetBody(vehicleIndex);
        ref readonly var target = ref objects[index];
        var mass = GetMass(target.Kind);
        var velocity = vehicle.GetVelocityAt(offset);
        var speed = velocity.Length();

        // The bumper hits the lower half, so the foot flies ahead and the top falls back over the vehicle.
        var spinAxis = Vector3.Cross(velocity, Vector3.UnitY);

        areKnockedOver[index] = true;
        knockOvers[knockOverCount++] = new KnockOver(index, vehicleIndex, vehicle.Pose.Position + offset, velocity);
        fragments.Add(
            new Fragment(FragmentKind.RoadsideObject, index),
            new RigidBody(target.Pose, target.HalfSize, mass, Friction)
            {
                LinearVelocity = velocity * SpeedFactor + Vector3.UnitY * (speed * GetRiseFactor(target.Kind)),
                AngularVelocity = spinAxis * (FootSpeedFactor / target.HalfSize.Y)
            });

        if (LampHead.Exists(target.Kind))
        {
            var pose = LampHead.GetPose(target);
            fragments.Add(
                new Fragment(FragmentKind.LampHead, index),
                new RigidBody(pose, LampHead.GetHalfSize(target.Kind), HeadMass, Friction)
                {
                    LinearVelocity = velocity * HeadSpeedFactor,
                    AngularVelocity = Vector3.Transform(new Vector3(1f, 0.6f, 0.4f), pose.Orientation) * HeadSpin
                });
        }

        // Acts at the center, so that the vehicle keeps its direction.
        vehicle.ApplyImpulse(velocity * -mass, Vector3.Zero);
    }
}
