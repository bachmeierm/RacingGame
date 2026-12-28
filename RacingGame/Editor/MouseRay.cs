using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Physics;

namespace RacingGame.Editor;

/// <summary>Everything that lies below the mouse.</summary>
/// <param name="Origin">The position of the camera.</param>
/// <param name="Direction">The normalized direction.</param>
internal readonly record struct MouseRay(WorldPosition Origin, Vector3 Direction)
{
    // Close to the horizon, a small movement of the mouse would move things by kilometers.
    private const float MaxDistance = 2000f;

    /// <param name="camera">The position and orientation of the camera.</param>
    /// <param name="fieldOfView">The vertical angle of view in radians.</param>
    /// <param name="mouse">The mouse in pixels from the upper left corner.</param>
    /// <param name="windowSize">The size of the window in pixels.</param>
    public static MouseRay Create(in Pose camera, float fieldOfView, Vector2 mouse, Vector2 windowSize)
    {
        var height = MathF.Tan(fieldOfView / 2f);
        var direction = new Vector3(
            (2f * mouse.X / windowSize.X - 1f) * height * windowSize.X / windowSize.Y,
            (1f - 2f * mouse.Y / windowSize.Y) * height,
            -1f);

        return new MouseRay(
            camera.Position, Vector3.Transform(Vector3.Normalize(direction), camera.Orientation));
    }

    public WorldPosition GetPoint(float distance) => Origin + Direction * distance;

    /// <param name="point">Any point of the plane.</param>
    /// <param name="normal">The normal of the plane.</param>
    /// <param name="hit">The point where the ray passes through the plane.</param>
    /// <returns>False if the plane is behind the camera or too far away.</returns>
    public bool TryHitPlane(WorldPosition point, Vector3 normal, out WorldPosition hit)
    {
        var distance = Vector3.Dot(point - Origin, normal) / Vector3.Dot(Direction, normal);
        var isHit = distance is > 0f and < MaxDistance;
        hit = isHit ? GetPoint(distance) : default;

        return isHit;
    }

    public bool TryHitTerrain(HeightField terrain, out WorldPosition hit)
    {
        const float step = HeightField.Spacing / 2f;
        const int refinements = 12;

        for (var distance = step; distance < MaxDistance; distance += step)
        {
            if (!IsBelow(terrain, GetPoint(distance)))
            {
                continue;
            }

            var above = distance - step;
            var below = distance;

            for (var i = 0; i < refinements; i++)
            {
                var middle = (above + below) / 2f;
                (above, below) = IsBelow(terrain, GetPoint(middle)) ? (above, middle) : (middle, below);
            }

            hit = GetPoint(below);
            return true;
        }

        hit = default;
        return false;
    }

    private static bool IsBelow(HeightField terrain, WorldPosition position) =>
        TerrainBrush.TryGetHeight(terrain, position.X, position.Z, out var height) && position.Y < height;
}
