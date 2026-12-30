using System.Numerics;

namespace RacingGame;

/// <summary>Where a camera is at one moment of a ride.</summary>
/// <param name="Time">In seconds since the start of the ride.</param>
/// <param name="Position">The place of the camera.</param>
/// <param name="Target">Where it looks.</param>
internal readonly record struct CameraKey(float Time, Vector3 Position, Vector3 Target);
