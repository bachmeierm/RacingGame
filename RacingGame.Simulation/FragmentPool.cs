using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation;

/// <summary>
/// The loose bodies of everything that was destroyed. Their number is limited, the oldest ones disappear when new ones
/// need room.
/// </summary>
internal sealed class FragmentPool
{
    public const int Capacity = 64;

    private readonly PhysicsWorld physics;
    private readonly int firstBody;
    private readonly Fragment[] fragments = new Fragment[Capacity];
    private int next;

    /// <param name="physics">Must have room for <see cref="Capacity"/> additional bodies.</param>
    public FragmentPool(PhysicsWorld physics)
    {
        this.physics = physics;
        firstBody = physics.Bodies.Length;
    }

    public ReadOnlySpan<Fragment> Fragments => fragments.AsSpan(0, physics.Bodies.Length - firstBody);

    public Pose GetInterpolatedPose(int index, float amount) => physics.GetInterpolatedPose(firstBody + index, amount);

    public void Add(in Fragment fragment, in RigidBody body)
    {
        if (Fragments.Length < Capacity)
        {
            physics.AddBody(body);
        }
        else
        {
            physics.ResetBody(firstBody + next, body);
        }

        fragments[next] = fragment;
        next = (next + 1) % Capacity;
    }

    /// <summary>Removes a fragment if it still exists.</summary>
    public void Remove(in Fragment fragment)
    {
        var index = Fragments.IndexOf(fragment);

        if (index < 0)
        {
            return;
        }

        // The last one takes its place.
        var last = Fragments.Length - 1;
        fragments[index] = fragments[last];
        physics.ResetBody(firstBody + index, physics.Bodies[firstBody + last]);
        physics.RemoveBodiesFrom(firstBody + last);
        next = last;
    }

    public void Clear()
    {
        physics.RemoveBodiesFrom(firstBody);
        next = 0;
    }
}
