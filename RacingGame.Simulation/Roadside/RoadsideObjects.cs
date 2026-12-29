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

    // How fast the foot of the object turns ahead of its center, as a share of the speed.
    private const float FootSpeedFactor = 0.35f;

    private readonly PhysicsWorld physics;
    private readonly FragmentPool fragments;
    private readonly StandingObject[] objects;
    private readonly bool[] areKnockedOver;
    private readonly KnockOver[] knockOvers;
    private int knockOverCount;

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

    /// <summary>Puts an object somewhere else, no matter whether it was knocked over.</summary>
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

    /// <summary>Knocks over everything that a vehicle touches. Must be called before the step of the physics.</summary>
    /// <param name="vehicleCount">The number of vehicles, which are the first bodies of the world.</param>
    public void Step(int vehicleCount)
    {
        knockOverCount = 0;

        for (var i = 0; i < objects.Length; i++)
        {
            for (var vehicle = 0; vehicle < vehicleCount && !areKnockedOver[i]; vehicle++)
            {
                if (!physics.GetBody(vehicle).IsDisabled &&
                    Touches(physics.GetBody(vehicle), objects[i], out var offset))
                {
                    KnockOver(i, ref physics.GetBody(vehicle), offset);
                }
            }
        }
    }

    private static float GetMass(RoadsideKind kind) => kind switch
    {
        RoadsideKind.StreetLamp or RoadsideKind.HarborLamp => 50f,
        RoadsideKind.Lantern => 40f,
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

    private void KnockOver(int index, ref RigidBody vehicle, Vector3 offset)
    {
        ref readonly var target = ref objects[index];
        var mass = GetMass(target.Kind);
        var velocity = vehicle.GetVelocityAt(offset);
        var speed = velocity.Length();

        // The bumper hits the lower half, so the foot flies ahead and the top falls back over the vehicle.
        var spinAxis = Vector3.Cross(velocity, Vector3.UnitY);

        areKnockedOver[index] = true;
        knockOvers[knockOverCount++] = new KnockOver(index, vehicle.Pose.Position + offset, velocity);
        fragments.Add(
            new Fragment(FragmentKind.RoadsideObject, index),
            new RigidBody(target.Pose, target.HalfSize, mass, Friction)
            {
                LinearVelocity = velocity * SpeedFactor + Vector3.UnitY * (speed * RiseFactor),
                AngularVelocity = spinAxis * (FootSpeedFactor / target.HalfSize.Y)
            });

        // Acts at the center, so that the vehicle keeps its direction.
        vehicle.ApplyImpulse(velocity * -mass, Vector3.Zero);
    }
}
