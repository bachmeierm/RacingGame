using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>What the camera sees. All positions given to the renderer are relative to the camera.</summary>
/// <param name="Orientation">Rotates from camera space, which looks along -Z, to world space.</param>
/// <param name="VerticalFieldOfView">The vertical angle of view in radians.</param>
/// <param name="X">The position of the camera in the world, which keeps patterns in place.</param>
/// <param name="Y">The height of the camera in the world.</param>
/// <param name="Z">The position of the camera in the world.</param>
public readonly record struct CameraView(
    Quaternion Orientation,
    float VerticalFieldOfView,
    double X,
    double Y,
    double Z)
{
    /// <summary>The distance in meters after which the ground pattern repeats.</summary>
    public const float GroundPatternSize = 10f;

    /// <summary>
    /// The camera position above the ground. X and Z are wrapped to <see cref="GroundPatternSize"/>, so that the ground
    /// pattern stays precise anywhere in the world.
    /// </summary>
    public Vector3 GroundPosition => new(Wrap(X), (float)Y, Wrap(Z));

    /// <returns>The position of the camera along a direction in the world.</returns>
    internal double GetDistanceAlong(Vector3 direction) => X * direction.X + Y * direction.Y + Z * direction.Z;

    private static float Wrap(double value) => (float)Math.IEEERemainder(value, GroundPatternSize);
}
