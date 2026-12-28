using System.Numerics;

namespace RacingGame.Rendering;

/// <remarks>Must match View.hlsli.</remarks>
internal readonly record struct ViewConstants(Matrix4x4 ViewProjection, Vector3 GroundPosition);
