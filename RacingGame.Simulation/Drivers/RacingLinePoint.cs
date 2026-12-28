using System.Numerics;

namespace RacingGame.Simulation.Drivers;

/// <param name="Position">On the surface of the road.</param>
/// <param name="Forward">The direction of the line.</param>
/// <param name="Curvature">Points to the center of the curve. The length is 1 / radius.</param>
/// <param name="Step">The distance to the next point in meters.</param>
/// <param name="Speed">The highest speed that the driver plans here in m/s.</param>
/// <param name="Drift">1 in a left curve that the driver drifts through, -1 in a right one, otherwise 0.</param>
public readonly record struct RacingLinePoint(
    WorldPosition Position,
    Vector3 Forward,
    Vector3 Curvature,
    float Step,
    float Speed,
    int Drift);
