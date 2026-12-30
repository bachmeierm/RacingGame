using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Position">The place that was hit, relative to the center of the body in meters.</param>
/// <param name="Push">How far and where the metal was pushed there, in meters.</param>
/// <remarks>Must match Car.hlsli.</remarks>
public readonly record struct CarDent(Vector3 Position, Vector3 Push);
