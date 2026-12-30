using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Police;

/// <summary>A shed that is open at the front. Whoever stands in it unseen escapes sooner.</summary>
/// <param name="Pose">The middle of the floor. The front is +Z.</param>
public readonly record struct HidingPlace(Pose Pose)
{
    /// <summary>Half of the room inside in meters, from the floor to the roof along Y.</summary>
    public static readonly Vector3 HalfSize = new(4f, 2.2f, 7f);

    private const float WallThickness = 0.3f;

    // Reaches into the ground, which may be slanted.
    private const float BuriedDepth = 1.5f;

    /// <returns>True if the place is inside.</returns>
    public bool Contains(WorldPosition position)
    {
        var offset = Vector3.Transform(position - Pose.Position, Quaternion.Conjugate(Pose.Orientation));

        return MathF.Abs(offset.X) < HalfSize.X && MathF.Abs(offset.Z) < HalfSize.Z &&
               offset.Y > -1f && offset.Y < 2f * HalfSize.Y;
    }

    /// <returns>Three walls and the roof.</returns>
    public StaticBox[] CreateBoxes()
    {
        var wallHeight = 2f * HalfSize.Y + BuriedDepth;
        var wallCenter = HalfSize.Y - BuriedDepth / 2f;
        var outside = HalfSize.X + WallThickness;

        return
        [
            CreateBox(
                Pose,
                new Vector3(-HalfSize.X - WallThickness / 2f, wallCenter, 0f),
                new Vector3(WallThickness, wallHeight, 2f * HalfSize.Z)),
            CreateBox(
                Pose,
                new Vector3(HalfSize.X + WallThickness / 2f, wallCenter, 0f),
                new Vector3(WallThickness, wallHeight, 2f * HalfSize.Z)),
            CreateBox(
                Pose,
                new Vector3(0f, wallCenter, -HalfSize.Z - WallThickness / 2f),
                new Vector3(2f * outside, wallHeight, WallThickness)),
            CreateBox(
                Pose,
                new Vector3(0f, 2f * HalfSize.Y + WallThickness / 2f, 0f),
                new Vector3(2f * outside + 0.6f, WallThickness, 2f * HalfSize.Z + 1.2f))
        ];
    }

    private static StaticBox CreateBox(in Pose pose, Vector3 center, Vector3 size) =>
        new(pose with { Position = pose.Position + Vector3.Transform(center, pose.Orientation) }, size / 2f);
}
