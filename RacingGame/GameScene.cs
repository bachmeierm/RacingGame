using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>The simulated world and how everything except the road and the terrain looks.</summary>
internal sealed class GameScene
{
    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);
    private static readonly Vector3 PlayerColor = new(0.05f, 0.25f, 0.8f);
    private static readonly Vector3 ParkedCarColor = new(0.45f, 0.45f, 0.5f);

    private readonly SceneObjects objects;
    private readonly BoxInstance[] instances;

    /// <param name="carSettings">How all cars drive.</param>
    /// <param name="road">The road, already cut into the terrain.</param>
    /// <param name="terrain">The landscape.</param>
    /// <param name="objects">What else there is.</param>
    /// <param name="playerStart">Where the player starts.</param>
    public GameScene(
        VehicleSettings carSettings,
        Road road,
        HeightField terrain,
        SceneObjects objects,
        Pose playerStart)
    {
        this.objects = objects;

        VehicleStart[] cars =
        [
            new VehicleStart(carSettings, playerStart, Vector3.Zero),
            .. objects.ParkedCars.Select(pose => new VehicleStart(carSettings, pose, Vector3.Zero))
        ];

        World = new GameWorld(
            objects.Boxes, cars, objects.Pylons, [RoadProfile.CreateCollision(road), .. objects.Collisions], terrain);
        instances = new BoxInstance[
            objects.Boxes.Length + cars.Length * TestCar.InstanceCount + objects.Pylons.Length];
    }

    public GameWorld World { get; }

    public Vehicle Player => World.Vehicles[0];

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The boxes relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<BoxInstance> CreateInstances(WorldPosition cameraPosition, float interpolationAmount)
    {
        for (var i = 0; i < objects.Boxes.Length; i++)
        {
            ref readonly var box = ref objects.Boxes[i];
            instances[i] = CreateInstance(box.Pose, box.HalfSize, objects.BoxColors[i], cameraPosition);
        }

        var next = objects.Boxes.Length;

        for (var i = 0; i < World.Vehicles.Length; i++)
        {
            var color = i == 0 ? PlayerColor : ParkedCarColor;
            var car = instances.AsSpan(next, TestCar.InstanceCount);
            TestCar.WriteInstances(World.Vehicles[i], color, cameraPosition, interpolationAmount, car);
            next += TestCar.InstanceCount;
        }

        for (var i = 0; i < World.Props.Length; i++)
        {
            var pose = World.GetInterpolatedPropPose(i, interpolationAmount);
            instances[next++] = CreateInstance(pose, SceneObjects.PylonHalfSize, PylonColor, cameraPosition);
        }

        return instances;
    }

    private static BoxInstance CreateInstance(in Pose pose, Vector3 halfSize, Vector3 color, WorldPosition origin) =>
        new(pose.Position - origin, pose.Orientation, halfSize, color);
}
