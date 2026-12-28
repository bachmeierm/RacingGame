using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roads;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>
/// The test area: a road on a mountainside, ramps, bumps, walls, hills, loose pylons, the car of the player and a
/// parked car.
/// </summary>
internal sealed class TestScene
{
    private static readonly Vector3 RampColor = new(0.85f, 0.35f, 0.05f);
    private static readonly Vector3 WallColor = new(0.35f, 0.38f, 0.45f);
    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);
    private static readonly Vector3 BumpColor = new(0.75f, 0.6f, 0.05f);
    private static readonly Vector3 PlayerColor = new(0.05f, 0.25f, 0.8f);
    private static readonly Vector3 ParkedCarColor = new(0.45f, 0.45f, 0.5f);
    private static readonly Vector3 PylonHalfSize = new(0.15f, 0.375f, 0.15f);

    private readonly StaticBox[] staticBoxes;
    private readonly Vector3[] staticColors;
    private readonly BoxInstance[] instances;
    private readonly MeshInstance[] meshInstances;

    /// <param name="carSettings">How both cars drive.</param>
    /// <param name="road">The road next to the test area, already cut into the terrain.</param>
    /// <param name="terrain">The mountainside.</param>
    /// <param name="playerStart">Where the player starts.</param>
    public TestScene(VehicleSettings carSettings, Road road, HeightField terrain, Pose playerStart)
    {
        var boxes = new List<(StaticBox Box, Vector3 Color)>
        {
            (CreateRamp(new WorldPosition(0, 0, -40), width: 6f, length: 12f, angle: 10f), RampColor),
            (CreateRamp(new WorldPosition(15, 0, -60), width: 6f, length: 10f, angle: 20f), RampColor),
            (CreateUpright(new WorldPosition(-20, 0, -50), new Vector3(0.5f, 2f, 30f)), WallColor),
            (CreateUpright(new WorldPosition(35, 0, -50), new Vector3(0.5f, 2f, 30f)), WallColor)
        };

        for (var i = 0; i < 3; i++)
        {
            // Two flat ramps form a bump that is 6 cm high.
            const float length = 0.7f;
            var start = new WorldPosition(0, 0, -16 - 5 * i);
            var end = start + new Vector3(0f, 0f, -2f * length);

            boxes.Add((CreateRamp(start, width: 5f, length, angle: 5f), BumpColor));
            boxes.Add((CreateRamp(end, width: 5f, length, angle: 5f, turn: 180f), BumpColor));
        }

        staticBoxes = [.. boxes.Select(item => item.Box)];
        staticColors = [.. boxes.Select(item => item.Color)];

        VehicleStart[] cars =
        [
            new VehicleStart(carSettings, playerStart, Vector3.Zero),
            new VehicleStart(carSettings, CreateCarPose(5, 1.5, -12), Vector3.Zero)
        ];

        var pylons = new RigidBody[10];

        for (var i = 0; i < pylons.Length; i++)
        {
            pylons[i] = CreatePylon(new WorldPosition(-8, 0, -20 - 8 * i));
        }

        var hills = new TestHills(new WorldPosition(0, 0, -200));
        Meshes = [hills.Mesh, .. RoadMeshes.Create(road), .. TerrainMeshes.Create(terrain)];
        meshInstances = new MeshInstance[Meshes.Length];

        World = new GameWorld(
            staticBoxes, cars, pylons, [hills.CreateCollision(), RoadProfile.CreateCollision(road)], terrain);
        instances = new BoxInstance[staticBoxes.Length + cars.Length * TestCar.InstanceCount + pylons.Length];
    }

    public GameWorld World { get; }

    /// <summary>All meshes, to be added to the renderer in this order.</summary>
    public SceneMesh[] Meshes { get; }

    public Vehicle Player => World.Vehicles[0];

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="interpolationAmount">The time between the last two steps of the simulation, from 0 to 1.</param>
    /// <returns>The boxes relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<BoxInstance> CreateInstances(WorldPosition cameraPosition, float interpolationAmount)
    {
        for (var i = 0; i < staticBoxes.Length; i++)
        {
            ref readonly var box = ref staticBoxes[i];
            instances[i] = CreateInstance(box.Pose, box.HalfSize, staticColors[i], cameraPosition);
        }

        var next = staticBoxes.Length;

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
            instances[next++] = CreateInstance(pose, PylonHalfSize, PylonColor, cameraPosition);
        }

        return instances;
    }

    /// <param name="cameraPosition">The origin of the result.</param>
    /// <returns>The meshes relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<MeshInstance> CreateMeshInstances(WorldPosition cameraPosition)
    {
        for (var i = 0; i < Meshes.Length; i++)
        {
            meshInstances[i] = new MeshInstance(i, Meshes[i].Origin - cameraPosition);
        }

        return meshInstances;
    }

    private static BoxInstance CreateInstance(in Pose pose, Vector3 halfSize, Vector3 color, WorldPosition origin) =>
        new(pose.Position - origin, pose.Orientation, halfSize, color);

    /// <summary>
    /// Creates a ramp that starts at ground level at the given position and rises along -Z, turned around the Y axis.
    /// </summary>
    private static StaticBox CreateRamp(WorldPosition start, float width, float length, float angle, float turn = 0f)
    {
        const float thickness = 0.5f;

        // The front side lies deep in the ground, otherwise a car that scrapes over the ground gets caught on it.
        const float buriedLength = 2f;

        var orientation = Quaternion.CreateFromYawPitchRoll(turn * MathF.PI / 180f, angle * MathF.PI / 180f, roll: 0f);
        var centerOffset = new Vector3(0f, -thickness / 2f, (buriedLength - length) / 2f);
        var position = start + Vector3.Transform(centerOffset, orientation);
        var size = new Vector3(width, thickness, length + buriedLength);

        return new StaticBox(new Pose(position, orientation), size / 2f);
    }

    /// <summary>Creates a box that stands on the ground at the given position.</summary>
    private static StaticBox CreateUpright(WorldPosition position, Vector3 size) =>
        new(new Pose(position + new Vector3(0f, size.Y / 2f, 0f), Quaternion.Identity), size / 2f);

    private static RigidBody CreatePylon(WorldPosition position)
    {
        var center = position + new Vector3(0f, PylonHalfSize.Y, 0f);
        return new RigidBody(new Pose(center, Quaternion.Identity), PylonHalfSize, mass: 5f, friction: 0.6f);
    }

    private static Pose CreateCarPose(double x, double y, double z) =>
        new(new WorldPosition(x, y, z), Quaternion.Identity);
}
