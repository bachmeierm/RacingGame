using System.Numerics;

namespace RacingGame.Simulation.Streets;

/// <summary>The level area where streets meet.</summary>
/// <param name="Center">The center relative to the origin of the network.</param>
/// <param name="Arms">The streets counterclockwise, seen from above.</param>
/// <param name="Corners">
/// The curb from each arm to the next one, starting and ending exactly at the edges of their lanes. Empty for a dead
/// end.
/// </param>
public sealed record StreetJunction(Vector3 Center, StreetArm[] Arms, CurbPoint[][] Corners);
