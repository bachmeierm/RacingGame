namespace RacingGame.RHI;

public abstract class GraphicsDevice : IDisposable
{
    public abstract Swapchain CreateSwapchain(uint width, uint height);

    /// <summary>
    /// Starts recording the next frame. Blocks while the GPU is too many frames behind.
    /// </summary>
    /// <returns>False if the swapchain no longer matches the window and needs <see cref="Swapchain.Resize"/>.</returns>
    public abstract bool TryBeginFrame(Swapchain swapchain, out Frame frame);

    /// <summary>Submits the frame and presents its back buffer.</summary>
    public abstract void EndFrame();

    public abstract void Dispose();
}
