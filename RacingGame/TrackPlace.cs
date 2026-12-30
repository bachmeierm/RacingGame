using System.Numerics;
using System.Text.Json.Serialization;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame;

/// <summary>A place on the ground, as it is stored. Its height follows from the ground.</summary>
/// <param name="X">The position in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="YawDegrees">The direction of the front, counterclockwise from +Z when seen from above.</param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
internal readonly record struct TrackPlace(double X, double Z, float YawDegrees)
{
    /// <param name="terrain">The ground.</param>
    public Pose GetPose(HeightField terrain)
    {
        terrain.TryGetHeight(X, Z, out var ground);

        return new Pose(
            new WorldPosition(X, ground, Z),
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(YawDegrees)));
    }
}
