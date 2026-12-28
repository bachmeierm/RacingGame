using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Vehicles;

/// <param name="Settings">How the vehicle drives.</param>
/// <param name="Pose">The initial position of the center of mass and the orientation.</param>
/// <param name="Velocity">The initial velocity in m/s.</param>
public readonly record struct VehicleStart(VehicleSettings Settings, Pose Pose, Vector3 Velocity);
