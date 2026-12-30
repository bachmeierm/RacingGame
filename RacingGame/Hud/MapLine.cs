using System.Numerics;
using RacingGame.Simulation.Roads;

namespace RacingGame.Hud;

/// <summary>A street on a map, or a part of it on one level.</summary>
/// <param name="Points">Its course in meters.</param>
/// <param name="Width">Its width in meters.</param>
/// <param name="Structure">Tunnels pass below other streets, bridges above them.</param>
/// <param name="Center">The center of a circle around all points.</param>
/// <param name="Radius">The radius of this circle.</param>
internal sealed record MapLine(
    Vector2[] Points, float Width, RoadStructure Structure, Vector2 Center, float Radius);
