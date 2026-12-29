using System.Numerics;
using RacingGame.Simulation;
using RacingGame.Simulation.Streets;

namespace RacingGame;

/// <summary>Follows the surface of the street below the camera, in which the city is reflected.</summary>
internal sealed class WetGround
{
    // Further away from the streets, reflections in them are not visible.
    private const float MaxDistance = 250f;

    // Streets change their slope at junctions. The mirror follows with this delay in seconds.
    private const float Delay = 0.25f;

    // A larger difference means that the camera has jumped.
    private const float MaxStep = 6f;

    private Vector3 normal = Vector3.UnitY;
    private double height;

    /// <param name="streets">The streets, or null without a city.</param>
    /// <param name="cameraPosition">The point of view.</param>
    /// <param name="deltaTime">The time since the last frame in seconds.</param>
    /// <returns>The surface relative to the camera, or null if no street is close.</returns>
    public Plane? Update(StreetNetwork? streets, WorldPosition cameraPosition, float deltaTime)
    {
        if (streets == null || !streets.TryFindSurface(cameraPosition, MaxDistance, out var surface))
        {
            return null;
        }

        // The height of the surface below the camera.
        var offset = surface.Center - cameraPosition;
        var target = cameraPosition.Y + Vector3.Dot(offset, surface.Up) / surface.Up.Y;
        var share = Math.Abs(target - height) > MaxStep ? 1f : 1f - MathF.Exp(-deltaTime / Delay);

        height += (target - height) * share;
        normal = Vector3.Normalize(Vector3.Lerp(normal, surface.Up, share));

        return new Plane(normal, (float)(cameraPosition.Y - height) * normal.Y);
    }
}
