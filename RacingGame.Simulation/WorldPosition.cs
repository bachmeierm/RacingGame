using System.Numerics;

namespace RacingGame.Simulation;

/// <summary>
/// A position in the world in meters. Uses <see cref="double"/>, because <see cref="float"/> would lose slow movement
/// far away from the origin. Everything relative to a position is a <see cref="Vector3"/>.
/// </summary>
public readonly record struct WorldPosition(double X, double Y, double Z)
{
    public static WorldPosition operator +(WorldPosition position, Vector3 offset) =>
        new(position.X + offset.X, position.Y + offset.Y, position.Z + offset.Z);

    /// <returns>The vector from <paramref name="origin"/> to <paramref name="position"/>.</returns>
    public static Vector3 operator -(WorldPosition position, WorldPosition origin) =>
        new((float)(position.X - origin.X), (float)(position.Y - origin.Y), (float)(position.Z - origin.Z));
}
