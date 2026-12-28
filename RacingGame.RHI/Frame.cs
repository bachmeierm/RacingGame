namespace RacingGame.RHI;

/// <summary>The frame being recorded. Only valid until <see cref="GraphicsDevice.EndFrame"/>.</summary>
/// <param name="Commands">Records the work of this frame.</param>
/// <param name="BackBuffer">
/// The swapchain image. Starts in <see cref="ResourceState.Undefined"/> and must end in
/// <see cref="ResourceState.Present"/>.
/// </param>
public readonly record struct Frame(CommandList Commands, TextureHandle BackBuffer);
