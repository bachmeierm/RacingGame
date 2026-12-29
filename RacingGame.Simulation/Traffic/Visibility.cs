using System.Numerics;

namespace RacingGame.Simulation.Traffic;

/// <summary>Decides whether the player could notice that something appears out of nothing or vanishes.</summary>
/// <remarks>The direction of view does not count, because the player can look back at any time.</remarks>
public static class Visibility
{
    // Closer than this in meters, the camera may see around the corner that hides something from the car.
    private const float NearDistance = 60f;

    // The eye is about where the camera is. The ray ends in front of the car, not in it.
    private const float EyeHeight = 2.5f;
    private const float TargetHeight = 1f;
    private const float TargetMargin = 5f;

    /// <param name="world">The walls and hills that hide things.</param>
    /// <param name="player">The place of the player.</param>
    /// <param name="position">A place on the ground.</param>
    public static bool CanSee(GameWorld world, WorldPosition player, WorldPosition position)
    {
        var eye = player + Vector3.UnitY * EyeHeight;
        var offset = position + Vector3.UnitY * TargetHeight - eye;
        var distance = offset.Length();

        return distance < NearDistance ||
               !world.TryCastRay(eye, offset / distance, distance - TargetMargin, out _);
    }
}
