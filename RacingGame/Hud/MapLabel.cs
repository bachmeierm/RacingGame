using System.Numerics;

namespace RacingGame.Hud;

/// <summary>The name of a street on a map.</summary>
/// <param name="Text">The name.</param>
/// <param name="Position">Its middle in meters.</param>
/// <param name="Direction">The direction of the street, never to the left, so that the name can be read.</param>
/// <param name="Length">The length of the street around it in meters.</param>
internal readonly record struct MapLabel(string Text, Vector2 Position, Vector2 Direction, float Length);
