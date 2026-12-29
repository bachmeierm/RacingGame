using System.Numerics;

namespace RacingGame.Cars;

/// <param name="Position">Relative to the center of the body.</param>
/// <param name="Normal">The normalized direction that the surface faces.</param>
internal readonly record struct SurfacePoint(Vector3 Position, Vector3 Normal)
{
    /// <returns>The same point on the other side of the car.</returns>
    public SurfacePoint Mirror() => new(
        Position with { X = -Position.X }, Normal with { X = -Normal.X });
}
