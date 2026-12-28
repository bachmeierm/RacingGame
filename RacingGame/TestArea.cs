using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>Ramps, bumps, walls, hills, loose pylons and a parked car on flat ground to tune the driving.</summary>
internal static class TestArea
{
    private static readonly Vector3 RampColor = new(0.85f, 0.35f, 0.05f);
    private static readonly Vector3 WallColor = new(0.35f, 0.38f, 0.45f);
    private static readonly Vector3 BumpColor = new(0.75f, 0.6f, 0.05f);

    public static SceneObjects Create()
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

        var pylons = new RigidBody[10];

        for (var i = 0; i < pylons.Length; i++)
        {
            pylons[i] = CreatePylon(new WorldPosition(-8, 0, -20 - 8 * i));
        }

        var hills = new TestHills(new WorldPosition(0, 0, -200));

        return new SceneObjects
        {
            Boxes = [.. boxes.Select(item => item.Box)],
            BoxColors = [.. boxes.Select(item => item.Color)],
            ParkedCars = [new Pose(new WorldPosition(5, 1.5, -12), Quaternion.Identity)],
            Pylons = pylons,
            Collisions = [hills.CreateCollision()],
            Meshes = [hills.Mesh]
        };
    }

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
        var center = position + new Vector3(0f, SceneObjects.PylonHalfSize.Y, 0f);
        var pose = new Pose(center, Quaternion.Identity);
        return new RigidBody(pose, SceneObjects.PylonHalfSize, mass: 5f, friction: 0.6f);
    }
}
