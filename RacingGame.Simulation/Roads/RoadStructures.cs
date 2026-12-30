using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Roads;

/// <summary>The solid parts of bridges and tunnels that follow from all roads together.</summary>
/// <param name="TunnelCover">The ground above the tunnels, or null without one.</param>
/// <param name="Pillars">What carries the bridges.</param>
public sealed record RoadStructures(TriangleMesh? TunnelCover, StaticBox[] Pillars)
{
    public static readonly RoadStructures None = new(null, []);
}
