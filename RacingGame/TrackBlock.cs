using System.Numerics;
using System.Text.Json.Serialization;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>A solid grey block in place of a building, as it is stored. Its height follows from the ground.</summary>
/// <param name="X">The position in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="YawDegrees">The direction of the front, counterclockwise from +Z when seen from above.</param>
/// <param name="Width">The size along the front in meters.</param>
/// <param name="Depth">The size behind the front in meters.</param>
/// <param name="Height">The height above the ground in meters.</param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
internal readonly record struct TrackBlock(
    double X, double Z, float YawDegrees, float Width, float Depth, float Height)
{
    public static readonly Vector3 Color = new(0.16f, 0.165f, 0.18f);

    // Reaches into the ground, which may be slanted.
    private const float BuriedDepth = 4f;

    /// <param name="terrain">The ground.</param>
    public StaticBox CreateBox(HeightField terrain)
    {
        terrain.TryGetHeight(X, Z, out var ground);
        var center = new WorldPosition(X, ground + (Height - BuriedDepth) / 2f, Z);
        var orientation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(YawDegrees));

        return new StaticBox(
            new Pose(center, orientation), new Vector3(Width, Height + BuriedDepth, Depth) / 2f);
    }
}
