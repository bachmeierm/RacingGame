namespace RacingGame.RHI;

public abstract class Swapchain : IDisposable
{
    public abstract uint Width { get; }

    public abstract uint Height { get; }

    /// <summary>The format of the back buffers. Does not change when resizing.</summary>
    public abstract PixelFormat Format { get; }

    /// <summary>
    /// Recreates the images for the new window size. Stalls until the GPU is idle. Does nothing if the images already
    /// match the window or while the window is minimized.
    /// </summary>
    public abstract void Resize(uint width, uint height);

    public abstract void Dispose();
}
