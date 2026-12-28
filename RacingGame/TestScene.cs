using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;

namespace RacingGame;

/// <summary>The static objects of the test area: ramps, walls and pylons.</summary>
internal sealed class TestScene
{
    private static readonly Vector3 RampColor = new(0.85f, 0.35f, 0.05f);
    private static readonly Vector3 WallColor = new(0.35f, 0.38f, 0.45f);
    private static readonly Vector3 PylonColor = new(0.9f, 0.08f, 0.25f);

    private readonly Box[] boxes;
    private readonly BoxInstance[] instances;

    public TestScene()
    {
        var list = new List<Box>();

        AddRamp(list, new WorldPosition(0, 0, -40), width: 6f, length: 12f, angle: 10f);
        AddRamp(list, new WorldPosition(15, 0, -60), width: 6f, length: 10f, angle: 20f);
        AddWall(list, new WorldPosition(-20, 0, -50), length: 30f);
        AddWall(list, new WorldPosition(35, 0, -50), length: 30f);

        for (var i = 0; i < 10; i++)
        {
            AddPylon(list, new WorldPosition(-8, 0, -20 - 8 * i));
        }

        boxes = [.. list];
        instances = new BoxInstance[boxes.Length];
    }

    /// <returns>The boxes relative to the camera. Only valid until the next call.</returns>
    public ReadOnlySpan<BoxInstance> CreateInstances(WorldPosition cameraPosition)
    {
        for (var i = 0; i < boxes.Length; i++)
        {
            ref readonly var box = ref boxes[i];
            instances[i] = new BoxInstance(box.Center - cameraPosition, box.Rotation, box.HalfSize, box.Color);
        }

        return instances;
    }

    /// <summary>Adds a ramp that rises along -Z, starting at ground level at the given position.</summary>
    private static void AddRamp(List<Box> boxes, WorldPosition start, float width, float length, float angle)
    {
        const float thickness = 0.5f;

        var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle * MathF.PI / 180f);
        var centerOffset = Vector3.Transform(new Vector3(0f, -thickness / 2f, -length / 2f), rotation);
        var halfSize = new Vector3(width, thickness, length) / 2f;

        boxes.Add(new Box(start + centerOffset, rotation, halfSize, RampColor));
    }

    private static void AddWall(List<Box> boxes, WorldPosition center, float length)
    {
        var halfSize = new Vector3(0.5f, 2f, length) / 2f;
        boxes.Add(new Box(center + new Vector3(0f, halfSize.Y, 0f), Quaternion.Identity, halfSize, WallColor));
    }

    private static void AddPylon(List<Box> boxes, WorldPosition position)
    {
        var halfSize = new Vector3(0.3f, 0.75f, 0.3f) / 2f;
        boxes.Add(new Box(position + new Vector3(0f, halfSize.Y, 0f), Quaternion.Identity, halfSize, PylonColor));
    }

    private readonly record struct Box(WorldPosition Center, Quaternion Rotation, Vector3 HalfSize, Vector3 Color);
}
