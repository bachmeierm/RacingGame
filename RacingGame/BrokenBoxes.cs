using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>The look of objects beside the road that a car has broken, and what remains of them in the ground.</summary>
internal static class BrokenBoxes
{
    /// <summary>The largest number of boxes that <see cref="WriteStump"/> writes.</summary>
    public const int MaxStumpCount = 5;

    // A pole bends this far above its foot in meters, where the bumper hits it, and by these angles.
    private const float BendHeight = 1.1f;
    private const float FootHeight = 0.25f;
    private const float FootAngle = 0.75f;
    private const float TopAngle = 0.12f;

    // Trees break where the bumper hits them, in meters above the ground.
    private const float StumpHeight = 0.4f;
    private const float StumpRadius = 0.1f;

    private static readonly Vector3 Bark = new(0.055f, 0.04f, 0.028f);
    private static readonly Vector3 FreshWood = new(0.24f, 0.17f, 0.1f);
    private static readonly Quaternion EighthTurn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 4f);

    /// <param name="kind">What it was.</param>
    /// <param name="pose">The center and orientation of its collision box.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="instances">Receives up to <see cref="RoadsideBoxes.MaxCount"/> boxes.</param>
    /// <returns>The number of boxes.</returns>
    public static int Write(
        RoadsideKind kind, in Pose pose, WorldPosition cameraPosition, Span<BoxInstance> instances)
    {
        if (!LampHead.Exists(kind) && kind != RoadsideKind.ShelterWall)
        {
            return RoadsideBoxes.Write(kind, pose, isLit: false, cameraPosition, instances);
        }

        var writer = new RoadsideWriter(pose, cameraPosition, instances);

        if (kind == RoadsideKind.ShelterWall)
        {
            PropBoxes.AddShelterWall(ref writer, isLit: false, hasGlass: false);
        }
        else
        {
            AddBentPole(ref writer, StandingObject.GetHalfSize(kind).Y, RoadsideBoxes.GetPoleRadius(kind));
        }

        return writer.Count;
    }

    /// <summary>Draws what stays in the ground.</summary>
    /// <param name="item">What was knocked over, at its initial place.</param>
    /// <param name="cameraPosition">The origin of the result.</param>
    /// <param name="instances">Receives up to <see cref="MaxStumpCount"/> boxes.</param>
    /// <returns>The number of boxes, 0 for everything that flies away as a whole.</returns>
    public static int WriteStump(in StandingObject item, WorldPosition cameraPosition, Span<BoxInstance> instances)
    {
        var writer = new RoadsideWriter(item.Pose, cameraPosition, instances);
        var ground = -item.HalfSize.Y;

        if (item.Kind == RoadsideKind.SmallTree)
        {
            AddTreeStump(ref writer, ground);
        }
        else if (LampHead.Exists(item.Kind))
        {
            var radius = RoadsideBoxes.GetPoleRadius(item.Kind);
            writer.Add(
                new Vector3(0f, ground + 0.02f, 0f), new Vector3(radius * 2f, 0.03f, radius * 2f), RoadsideBoxes.Steel);
            writer.Add(
                new Vector3(0f, ground + FootHeight / 2f, 0.02f),
                new Vector3(radius, FootHeight / 2f + 0.05f, radius),
                RoadsideBoxes.Steel,
                rotation: Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.3f));
        }

        return writer.Count;
    }

    /// <summary>The foot of the pole is bent most, and the rest leans the other way a little.</summary>
    private static void AddBentPole(ref RoadsideWriter writer, float halfHeight, float radius)
    {
        var bend = new Vector3(0f, BendHeight - halfHeight, 0f);
        AddPiece(ref writer, bend, -Vector3.UnitY, BendHeight - FootHeight, FootAngle, radius);
        AddPiece(ref writer, bend, Vector3.UnitY, halfHeight, 0f, radius);
        AddPiece(
            ref writer,
            bend + Vector3.UnitY * halfHeight,
            Vector3.UnitY,
            halfHeight - BendHeight,
            TopAngle,
            radius);
    }

    private static void AddPiece(
        ref RoadsideWriter writer, Vector3 start, Vector3 direction, float length, float angle, float radius)
    {
        var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, angle);
        writer.Add(
            start + Vector3.Transform(direction, rotation) * (length / 2f),
            new Vector3(radius, length / 2f + radius / 2f, radius),
            RoadsideBoxes.Steel,
            rotation: rotation);
    }

    private static void AddTreeStump(ref RoadsideWriter writer, float ground)
    {
        // The stump continues into the ground, which may be slanted.
        var center = new Vector3(0f, ground + StumpHeight / 2f - 0.1f, 0f);
        var halfSize = new Vector3(StumpRadius, StumpHeight / 2f + 0.1f, StumpRadius);
        writer.Add(center, halfSize, Bark);
        writer.Add(center, halfSize, Bark, rotation: EighthTurn);

        // The wood is torn along its fibers.
        ReadOnlySpan<Vector4> splinters =
            [new(0.03f, 0.1f, 0.05f, 0.16f), new(-0.05f, 0.05f, 0.02f, -0.2f), new(0.02f, 0.03f, -0.05f, 0.35f)];

        foreach (var splinter in splinters)
        {
            writer.Add(
                new Vector3(splinter.X, ground + StumpHeight + splinter.Y, splinter.Z),
                new Vector3(0.03f, 0.1f, 0.025f),
                FreshWood,
                rotation: Quaternion.CreateFromAxisAngle(Vector3.UnitZ, splinter.W));
        }
    }
}
