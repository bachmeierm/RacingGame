using System.Numerics;

namespace RacingGame.Hud;

/// <summary>A street on a map.</summary>
/// <param name="Points">Its course in meters.</param>
/// <param name="Width">Its width in meters.</param>
/// <param name="Center">The center of a circle around all points.</param>
/// <param name="Radius">The radius of this circle.</param>
internal sealed record MapLine(Vector2[] Points, float Width, Vector2 Center, float Radius);
