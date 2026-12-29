using System.Numerics;

namespace RacingGame.Hud;

/// <summary>A landmark on a map.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Position">Its place in meters.</param>
internal readonly record struct MapLandmark(string Name, Vector2 Position);
