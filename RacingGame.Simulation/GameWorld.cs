using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation;

/// <summary>Everything that moves according to the rules of the game.</summary>
public sealed class GameWorld
{
    private readonly PhysicsWorld physics;
    private readonly Vehicle[] vehicles;

    /// <param name="staticBoxes">The immovable obstacles.</param>
    /// <param name="starts">The vehicles.</param>
    /// <param name="props">Loose objects that vehicles can push away.</param>
    /// <param name="staticMeshes">The immovable surfaces.</param>
    /// <param name="terrain">The landscape, if there is one.</param>
    public GameWorld(
        ReadOnlySpan<StaticBox> staticBoxes,
        ReadOnlySpan<VehicleStart> starts,
        ReadOnlySpan<RigidBody> props,
        ReadOnlySpan<TriangleMesh> staticMeshes = default,
        HeightField? terrain = null)
    {
        // The vehicles come first, followed by the props.
        var bodies = new RigidBody[starts.Length + props.Length];

        for (var i = 0; i < starts.Length; i++)
        {
            bodies[i] = Vehicle.CreateBody(starts[i]);
        }

        props.CopyTo(bodies.AsSpan(starts.Length));

        physics = new PhysicsWorld(staticBoxes, bodies, staticMeshes, terrain);
        vehicles = new Vehicle[starts.Length];

        for (var i = 0; i < starts.Length; i++)
        {
            vehicles[i] = new Vehicle(physics, i, starts[i].Settings);
        }
    }

    public ReadOnlySpan<Vehicle> Vehicles => vehicles;

    public ReadOnlySpan<RigidBody> Props => physics.Bodies[vehicles.Length..];

    /// <param name="index">The index in <see cref="Props"/>.</param>
    /// <param name="amount">0 for the state before the last step, 1 for the current one.</param>
    public Pose GetInterpolatedPropPose(int index, float amount) =>
        physics.GetInterpolatedPose(vehicles.Length + index, amount);

    /// <summary>Advances the world by <see cref="PhysicsWorld.TimeStep"/>.</summary>
    public void Step()
    {
        foreach (var vehicle in vehicles)
        {
            vehicle.ApplyForces();
        }

        physics.Step();

        foreach (var vehicle in vehicles)
        {
            vehicle.UpdateWheels();
        }
    }
}
