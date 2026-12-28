using System.Numerics;
using RacingGame.RHI;

namespace RacingGame.Rendering;

public sealed class Renderer : IDisposable
{
    private static readonly Vector4 NightSky = new(0.005f, 0.008f, 0.02f, 1f);

    private readonly GraphicsDevice device;
    private readonly Swapchain swapchain;

    public Renderer(GraphicsDevice device, uint width, uint height)
    {
        this.device = device;
        swapchain = device.CreateSwapchain(width, height);
    }

    /// <param name="width">The current width of the window in pixels.</param>
    /// <param name="height">The current height of the window in pixels.</param>
    /// <returns>False if nothing could be drawn, because the window is minimized or changed its size.</returns>
    public bool Render(uint width, uint height)
    {
        if (width != swapchain.Width || height != swapchain.Height)
        {
            swapchain.Resize(width, height);
        }

        if (!device.TryBeginFrame(swapchain, out var frame))
        {
            swapchain.Resize(width, height);
            return false;
        }

        var commands = frame.Commands;

        commands.Transition(frame.BackBuffer, ResourceState.Undefined, ResourceState.ColorTarget);
        commands.BeginRendering(new ColorAttachment(frame.BackBuffer, NightSky));
        commands.EndRendering();
        commands.Transition(frame.BackBuffer, ResourceState.ColorTarget, ResourceState.Present);

        device.EndFrame();

        return true;
    }

    public void Dispose()
    {
        swapchain.Dispose();
    }
}
