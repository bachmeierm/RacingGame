using System.Numerics;

namespace RacingGame.Rendering;

/// <param name="Position">The center relative to the camera.</param>
/// <param name="Rotation">The rotation from box space to world space.</param>
/// <param name="HalfSize">Half of the edge lengths.</param>
/// <param name="Color">The linear RGB color.</param>
/// <remarks>Must match Box.hlsl.</remarks>
public readonly record struct BoxInstance(Vector3 Position, Quaternion Rotation, Vector3 HalfSize, Vector3 Color);
