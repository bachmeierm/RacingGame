using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation;

/// <summary>Everything that moves according to the rules of the game.</summary>
public sealed class GameWorld
{
    private readonly PhysicsWorld physics;
    private readonly Vehicle[] vehicles;

    public GameWorld(ReadOnlySpan<StaticBox> staticBoxes, ReadOnlySpan<VehicleStart> starts)
    {
        var bodies = new RigidBody[starts.Length];

        for (var i = 0; i < starts.Length; i++)
        {
            bodies[i] = Vehicle.CreateBody(starts[i]);
        }

        physics = new PhysicsWorld(staticBoxes, bodies);
        vehicles = new Vehicle[starts.Length];

        for (var i = 0; i < starts.Length; i++)
        {
            vehicles[i] = new Vehicle(physics, i, starts[i].Settings);
        }
    }

    public ReadOnlySpan<Vehicle> Vehicles => vehicles;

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
