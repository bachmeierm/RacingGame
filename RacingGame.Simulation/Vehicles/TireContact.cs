using System.Numerics;

namespace RacingGame.Simulation.Vehicles;

/// <summary>Where a tire touched the ground in the last step.</summary>
/// <param name="Position">The point on the surface.</param>
/// <param name="Normal">The normal of the surface.</param>
/// <param name="Velocity">The velocity of the vehicle at this point.</param>
/// <param name="SlipSpeed">How fast the rubber slides over the surface in m/s, 0 while it rolls.</param>
/// <param name="IsLoose">True on gravel, dirt and terrain.</param>
public readonly record struct TireContact(
    WorldPosition Position,
    Vector3 Normal,
    Vector3 Velocity,
    float SlipSpeed,
    bool IsLoose);
