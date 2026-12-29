using System.Numerics;

namespace RacingGame.Simulation.Drivers;

/// <param name="Position">On the surface of the road.</param>
/// <param name="Forward">The direction of the line.</param>
/// <param name="Right">The direction across the road.</param>
/// <param name="Up">The direction away from the surface.</param>
/// <param name="Curvature">Points to the center of the curve. The length is 1 / radius.</param>
/// <param name="Distance">The distance from the start along the line in meters.</param>
/// <param name="RoomLeft">How far a car can leave the line to the left without leaving the lanes in meters.</param>
/// <param name="RoomRight">How far a car can leave the line to the right without leaving the lanes in meters.</param>
/// <param name="Speed">The highest speed that the driver plans here in m/s.</param>
/// <param name="Drift">1 in a left curve that the driver drifts through, -1 in a right one, otherwise 0.</param>
public readonly record struct RacingLinePoint(
    WorldPosition Position,
    Vector3 Forward,
    Vector3 Right,
    Vector3 Up,
    Vector3 Curvature,
    float Distance,
    float RoomLeft,
    float RoomRight,
    float Speed,
    int Drift);
