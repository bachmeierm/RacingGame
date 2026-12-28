using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Vehicles;

namespace RacingGame;

/// <summary>
/// The test area: ramps, bumps, walls, pylons and cars. One car falls and stands, the other rolls over the bumps to a
/// ramp.
/// </summary>
internal sealed class TestScene
{
    private static readonly Vector3 RampColor = new(0.85f, 0.35f, 0.05f);
    private static readonly Vector3 WallColor = new(0.35f, 0.38f, 0.45f);
    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);
    private static readonly Vector3 BumpColor = new(0.75f, 0.6f, 0.05f);
    private static readonly Vector3 CarColor = new(0.05f, 0.25f, 0.8f);

    private readonly StaticBox[] staticBoxes;
    private readonly Vector3[] staticColors;
    private readonly VehicleStart[] cars;
    private readonly BoxInstance[] instances;

    public TestScene()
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

        for (var i = 0; i < 10; i++)
        {
            var position = new WorldPosition(-8, 0, -20 - 8 * i);
            boxes.Add((CreateUpright(position, new Vector3(0.3f, 0.75f, 0.3f)), PylonColor));
        }

        staticBoxes = [.. boxes.Select(item => item.Box)];
        staticColors = [.. boxes.Select(item => item.Color)];

        cars =
        [
            new VehicleStart(TestCar.Settings, CreateCarPose(5, 1.55, -12), Vector3.Zero),
            new VehicleStart(TestCar.Settings, CreateCarPose(0, 0.5, -8), new Vector3(0f, 0f, -12f))
        ];

        World = new GameWorld(staticBoxes, cars);
        instances = new BoxInstance[staticBoxes.Length + cars.Length * TestCar.InstanceCount];
    }

    public GameWorld World { get; }

    /// <summary>Puts the cars back to their start.</summary>
    public void Reset()
    {
        for (var i = 0; i < cars.Length; i++)
        {
            World.Vehicles[i].Reset(cars[i].Pose, cars[i].Velocity);
        }
    }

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

        for (var i = 0; i < cars.Length; i++)
        {
            var start = staticBoxes.Length + i * TestCar.InstanceCount;
            TestCar.WriteInstances(
                World.Vehicles[i], CarColor, cameraPosition, interpolationAmount, instances.AsSpan(start));
        }

        return instances;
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

    private static Pose CreateCarPose(double x, double y, double z) =>
        new(new WorldPosition(x, y, z), Quaternion.Identity);
}
