using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Roadside;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation;

/// <summary>Everything that moves according to the rules of the game.</summary>
public sealed class GameWorld
{
    /// <summary>The largest possible number of <see cref="Fragments"/>.</summary>
    public const int MaxFragmentCount = FragmentPool.Capacity;

    private readonly PhysicsWorld physics;
    private readonly Vehicle[] vehicles;
    private readonly int propCount;
    private readonly RailPart[] railParts;
    private readonly FragmentPool fragments;
    private readonly RailFragments railFragments;
    private readonly RoadsideObjects roadside;

    /// <param name="staticBoxes">The immovable obstacles.</param>
    /// <param name="starts">The vehicles.</param>
    /// <param name="props">Loose objects that vehicles can push away.</param>
    /// <param name="staticMeshes">The immovable surfaces.</param>
    /// <param name="terrain">The landscape, if there is one.</param>
    /// <param name="railParts">The parts of the breakable guardrails in the meshes.</param>
    /// <param name="barrierSettings">What guardrails withstand. Without a value, they never break.</param>
    /// <param name="roadside">What stands beside the road until a vehicle knocks it over.</param>
    public GameWorld(
        ReadOnlySpan<StaticBox> staticBoxes,
        ReadOnlySpan<VehicleStart> starts,
        ReadOnlySpan<RigidBody> props,
        ReadOnlySpan<TriangleMesh> staticMeshes = default,
        HeightField? terrain = null,
        ReadOnlySpan<RailPart> railParts = default,
        BarrierSettings? barrierSettings = null,
        ReadOnlySpan<StandingObject> roadside = default)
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
        physics = new PhysicsWorld(
            staticBoxes, bodies, [.. staticMeshes, .. LampCollision.Create(roadside)], terrain, FragmentPool.Capacity)
        {
            BarrierSettings = barrierSettings
        };
        fragments = new FragmentPool(physics);
        railFragments = new RailFragments(fragments, this.railParts);
        this.roadside = new RoadsideObjects(physics, fragments, roadside);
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

    /// <summary>Everything that stands beside the road, no matter whether it was knocked over.</summary>
    public ReadOnlySpan<StandingObject> Roadside => roadside.Objects;

    /// <summary>What everything that broke off or was knocked over was before.</summary>
    public ReadOnlySpan<Fragment> Fragments => fragments.Fragments;

    /// <summary>The roadside objects that vehicles hit in the last step.</summary>
    public ReadOnlySpan<KnockOver> KnockOvers => roadside.KnockOvers;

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

    /// <param name="index">The index in <see cref="Roadside"/>.</param>
    public bool IsKnockedOver(int index) => roadside.IsKnockedOver(index);

    /// <param name="index">The index in <see cref="Fragments"/>.</param>
    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedFragmentPose(int index, float amount) => fragments.GetInterpolatedPose(index, amount);

    /// <summary>Puts an object beside the road somewhere else, no matter whether it was knocked over.</summary>
    /// <param name="index">The index in <see cref="Roadside"/>.</param>
    /// <param name="pose">The new place of its center.</param>
    public void PlaceRoadside(int index, in Pose pose) => roadside.Place(index, pose);

    /// <summary>Takes an object beside the road out of the world.</summary>
    /// <param name="index">The index in <see cref="Roadside"/>.</param>
    public void RemoveRoadside(int index) => roadside.Remove(index);

    /// <summary>Lets an object beside the road fall that was not knocked over.</summary>
    /// <param name="index">The index in <see cref="Roadside"/>.</param>
    /// <param name="velocity">How it starts to move in m/s.</param>
    public void DropRoadside(int index, Vector3 velocity) => roadside.Drop(index, velocity);

    /// <summary>
    /// Puts up what was knocked over far away from the player, one object at a time. Must be called in every step.
    /// </summary>
    public void RestoreDistantRoadside(WorldPosition player) => roadside.RestoreDistant(player);

    /// <summary>Lets parts fall off a vehicle, which keeps its shape.</summary>
    public void BreakPartsOff(Vehicle vehicle) => CarDebris.Add(fragments, vehicle);

    /// <summary>Repairs all guardrails, puts up what was knocked over and removes everything loose.</summary>
    public void RestoreTrack()
    {
        physics.RestorePieces();
        roadside.Restore();
        fragments.Clear();
    }

    /// <summary>Advances the world by <see cref="PhysicsWorld.TimeStep"/>.</summary>
    public void Step()
    {
        foreach (var vehicle in vehicles)
        {
            if (vehicle.IsActive)
            {
                vehicle.ApplyForces();
            }
        }

        roadside.Step(vehicles.Length);
        physics.Step();

        foreach (ref readonly var impact in physics.Breaks)
        {
            railFragments.Add(impact);
        }

        foreach (var vehicle in vehicles)
        {
            if (vehicle.IsActive)
            {
                vehicle.UpdateWheels();
            }
        }
    }
}
