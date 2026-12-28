using System.Numerics;

namespace RacingGame.RHI;

/// <summary>A render target that is cleared when rendering begins.</summary>
/// <param name="Texture">The texture, which must be in <see cref="ResourceState.ColorTarget"/>.</param>
/// <param name="ClearColor">The clear color in linear RGBA.</param>
public readonly record struct ColorAttachment(TextureHandle Texture, Vector4 ClearColor);
