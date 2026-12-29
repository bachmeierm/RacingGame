using System.Numerics;

namespace RacingGame.Rendering;

/// <summary>A plant or a rock that never moves.</summary>
/// <param name="Position">Where it touches the ground, relative to the origin of its batch.</param>
/// <param name="Yaw">The rotation around the vertical axis in radians.</param>
/// <param name="Scale">The factor for the size of the shape.</param>
/// <remarks>Must match Nature.hlsl.</remarks>
public readonly record struct NatureInstance(Vector3 Position, float Yaw, float Scale);
