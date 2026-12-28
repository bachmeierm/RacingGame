using System.Numerics;

namespace RacingGame.RHI;

/// <param name="Texture">The render target, which must be in <see cref="ResourceState.ColorTarget"/>.</param>
/// <param name="ClearColor">The clear color in linear RGBA, or null to draw on top of the existing contents.</param>
public readonly record struct ColorAttachment(TextureHandle Texture, Vector4? ClearColor);
