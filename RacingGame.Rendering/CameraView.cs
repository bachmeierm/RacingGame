using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>What the camera sees. All positions given to the renderer are relative to the camera.</summary>
/// <param name="Orientation">Rotates from camera space, which looks along -Z, to world space.</param>
/// <param name="VerticalFieldOfView">The vertical angle of view in radians.</param>
/// <param name="GroundPosition">
/// The camera position above the ground. X and Z are wrapped to <see cref="GroundPatternSize"/>, so that the ground
/// pattern stays precise anywhere in the world.
/// </param>
public readonly record struct CameraView(Quaternion Orientation, float VerticalFieldOfView, Vector3 GroundPosition)
{
    /// <summary>The distance in meters after which the ground pattern repeats.</summary>
    public const float GroundPatternSize = 10f;
}
