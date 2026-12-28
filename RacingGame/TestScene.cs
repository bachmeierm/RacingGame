using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>The test area: ramps, walls, pylons and boxes that fall on them.</summary>
internal sealed class TestScene
{
    private static readonly Vector3 RampColor = new(0.85f, 0.35f, 0.05f);
    private static readonly Vector3 WallColor = new(0.35f, 0.38f, 0.45f);
    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);
    private static readonly Vector3 FallingBoxColor = new(0.1f, 0.7f, 0.35f);

    private readonly StaticBox[] staticBoxes;
    private readonly Vector3[] staticColors;
    private readonly RigidBody[] fallingBoxes;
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

        for (var i = 0; i < 10; i++)
        {
            var position = new WorldPosition(-8, 0, -20 - 8 * i);
            boxes.Add((CreateUpright(position, new Vector3(0.3f, 0.75f, 0.3f)), PylonColor));
        }

        staticBoxes = [.. boxes.Select(item => item.Box)];
        staticColors = [.. boxes.Select(item => item.Color)];

        fallingBoxes =
        [
            CreateFallingBox(new WorldPosition(-4, 4, -18), new Vector3(1f, 1f, 1f), tilt: 0.3f),
            CreateFallingBox(new WorldPosition(4, 7, -20), new Vector3(1.8f, 1.2f, 4f), tilt: 0.6f),
            CreateFallingBox(new WorldPosition(0, 8, -46), new Vector3(1.5f, 1f, 2f), tilt: 0.4f),
            CreateFallingBox(new WorldPosition(15, 10, -65), new Vector3(1f, 2f, 1f), tilt: 0.9f),
            CreateFallingBox(new WorldPosition(-20, 8, -42), new Vector3(1.2f, 1.2f, 1.2f), tilt: 0.5f)
        ];

        World = new PhysicsWorld(staticBoxes, fallingBoxes);
        instances = new BoxInstance[staticBoxes.Length + fallingBoxes.Length];
    }

    public PhysicsWorld World { get; }

    /// <summary>Lets the boxes fall again from the start.</summary>
    public void Reset()
    {
        for (var i = 0; i < fallingBoxes.Length; i++)
        {
            World.ResetBody(i, fallingBoxes[i]);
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

        for (var i = 0; i < fallingBoxes.Length; i++)
        {
            var pose = World.GetInterpolatedPose(i, interpolationAmount);
            instances[staticBoxes.Length + i] =
                CreateInstance(pose, fallingBoxes[i].HalfSize, FallingBoxColor, cameraPosition);
        }

        return instances;
    }

    private static BoxInstance CreateInstance(in Pose pose, Vector3 halfSize, Vector3 color, WorldPosition origin) =>
        new(pose.Position - origin, pose.Orientation, halfSize, color);

    /// <summary>Creates a ramp that rises along -Z, starting at ground level at the given position.</summary>
    private static StaticBox CreateRamp(WorldPosition start, float width, float length, float angle)
    {
        const float thickness = 0.5f;

        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle * MathF.PI / 180f);
        var centerOffset = Vector3.Transform(new Vector3(0f, -thickness / 2f, -length / 2f), orientation);

        return new StaticBox(new Pose(start + centerOffset, orientation), new Vector3(width, thickness, length) / 2f);
    }

    /// <summary>Creates a box that stands on the ground at the given position.</summary>
    private static StaticBox CreateUpright(WorldPosition position, Vector3 size) =>
        new(new Pose(position + new Vector3(0f, size.Y / 2f, 0f), Quaternion.Identity), size / 2f);

    private static RigidBody CreateFallingBox(WorldPosition position, Vector3 size, float tilt)
    {
        const float density = 200f;
        const float friction = 0.7f;

        var orientation = Quaternion.CreateFromYawPitchRoll(tilt, tilt, tilt);
        return new RigidBody(new Pose(position, orientation), size / 2f, density * size.X * size.Y * size.Z, friction);
    }
}
