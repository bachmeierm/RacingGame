using Silk.NET.Maths;
using Silk.NET.Windowing;

var options = WindowOptions.DefaultVulkan with
{
    Title = "Nightshift",
    Size = new Vector2D<int>(1280, 720)
};

using var window = Window.Create(options);
window.Initialize();

// Polls instead of using IsEventDriven, which sometimes misses the close request of an idle window.
while (!window.IsClosing)
{
    window.DoEvents();

    // Nothing is drawn yet, so no swapchain paces the loop.
    Thread.Sleep(millisecondsTimeout: 5);
}
