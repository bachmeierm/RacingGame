using RacingGame.Rendering;
using RacingGame.RHI.Vulkan;
using Silk.NET.Maths;
using Silk.NET.Windowing;

var options = WindowOptions.DefaultVulkan with
{
    Title = "Nightshift",
    Size = new Vector2D<int>(1280, 720)
};

using var window = Window.Create(options);
window.Initialize();

#if DEBUG
Action<string>? onValidationMessage = Console.Error.WriteLine;
#else
Action<string>? onValidationMessage = null;
#endif

using var device = new VulkanDevice(window.VkSurface!, onValidationMessage);

var size = window.FramebufferSize;
using var renderer = new Renderer(device, (uint)size.X, (uint)size.Y);

// Polls instead of using IsEventDriven, which sometimes misses the close request of an idle window.
while (!window.IsClosing)
{
    window.DoEvents();
    size = window.FramebufferSize;

    if (!renderer.Render((uint)size.X, (uint)size.Y))
    {
        // Presenting paces the loop. Without it, a minimized window would occupy a CPU core.
        Thread.Sleep(millisecondsTimeout: 5);
    }
}
