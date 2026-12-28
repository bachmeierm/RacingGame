using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation;

/// <summary>Everything that moves according to the rules of the game.</summary>
public sealed class GameWorld
{
    /// <summary>The largest possible <see cref="FragmentCount"/>.</summary>
    public const int MaxFragmentCount = RailFragments.Capacity;

    private readonly PhysicsWorld physics;
    private readonly Vehicle[] vehicles;
    private readonly int propCount;
    private readonly RailPart[] railParts;
    private readonly RailFragments fragments;

    /// <param name="staticBoxes">The immovable obstacles.</param>
    /// <param name="starts">The vehicles.</param>
    /// <param name="props">Loose objects that vehicles can push away.</param>
    /// <param name="staticMeshes">The immovable surfaces.</param>
    /// <param name="terrain">The landscape, if there is one.</param>
    /// <param name="railParts">The parts of the breakable guardrails in the meshes.</param>
    /// <param name="barrierSettings">What guardrails withstand. Without a value, they never break.</param>
    public GameWorld(
        ReadOnlySpan<StaticBox> staticBoxes,
        ReadOnlySpan<VehicleStart> starts,
        ReadOnlySpan<RigidBody> props,
        ReadOnlySpan<TriangleMesh> staticMeshes = default,
        HeightField? terrain = null,
        ReadOnlySpan<RailPart> railParts = default,
        BarrierSettings? barrierSettings = null)
    {
        // The vehicles come first, followed by the props.
        var bodies = new RigidBody[starts.Length + props.Length];

        for (var i = 0; i < starts.Length; i++)
        {
            bodies[i] = Vehicle.CreateBody(starts[i]);
        }

        props.CopyTo(bodies.AsSpan(starts.Length));

        propCount = props.Length;
        this.railParts = railParts.ToArray();
        physics = new PhysicsWorld(staticBoxes, bodies, staticMeshes, terrain, RailFragments.Capacity)
        {
            BarrierSettings = barrierSettings
        };
        fragments = new RailFragments(physics, this.railParts);
        vehicles = new Vehicle[starts.Length];

        for (var i = 0; i < starts.Length; i++)
        {
            vehicles[i] = new Vehicle(physics, i, starts[i].Settings);
        }
    }

    public ReadOnlySpan<Vehicle> Vehicles => vehicles;

    public ReadOnlySpan<RigidBody> Props => physics.Bodies.Slice(vehicles.Length, propCount);

    /// <summary>The parts of all breakable guardrails, no matter whether they are broken.</summary>
    public ReadOnlySpan<RailPart> RailParts => railParts;

    /// <summary>The number of loose parts of broken guardrails.</summary>
    public int FragmentCount => fragments.Count;

    /// <summary>The guardrail pieces that broke in the last step. The body index is that of the vehicle.</summary>
    public ReadOnlySpan<BarrierBreak> Breaks => physics.Breaks;

    /// <summary>Can be replaced at any time.</summary>
    public BarrierSettings? BarrierSettings
    {
        get => physics.BarrierSettings;
        set => physics.BarrierSettings = value;
    }

    /// <param name="index">The index in <see cref="Props"/>.</param>
    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedPropPose(int index, float amount) =>
        physics.GetInterpolatedPose(vehicles.Length + index, amount);

    /// <inheritdoc cref="PhysicsWorld.TryCastRay"/>
    public bool TryCastRay(WorldPosition origin, Vector3 direction, float maxDistance, out RayHit closest) =>
        physics.TryCastRay(origin, direction, maxDistance, out closest);

    /// <returns>True if the piece of the part is broken.</returns>
    public bool IsBroken(in RailPart part) => physics.IsBroken(part.Piece);

    /// <param name="index">Less than <see cref="FragmentCount"/>.</param>
    /// <returns>The part that the fragment was in the intact guardrail.</returns>
    public ref readonly RailPart GetFragmentPart(int index) => ref railParts[fragments.GetPart(index)];

    /// <param name="index">Less than <see cref="FragmentCount"/>.</param>
    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedFragmentPose(int index, float amount) => fragments.GetInterpolatedPose(index, amount);

    /// <summary>Repairs all guardrails and removes their loose parts.</summary>
    public void RestoreGuardrails()
    {
        physics.RestorePieces();
        fragments.Clear();
    }

    /// <summary>Advances the world by <see cref="PhysicsWorld.TimeStep"/>.</summary>
    public void Step()
    {
        foreach (var vehicle in vehicles)
        {
            vehicle.ApplyForces();
        }

        physics.Step();

        foreach (ref readonly var impact in physics.Breaks)
        {
            fragments.Add(impact);
        }

        foreach (var vehicle in vehicles)
        {
            vehicle.UpdateWheels();
        }
    }
}
