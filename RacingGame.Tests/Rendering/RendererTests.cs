using System.Collections.Concurrent;
using NUnit.Framework;
using RacingGame.Rendering;
using RacingGame.RHI.Vulkan;
using Silk.NET.Maths;
using Silk.NET.Windowing;

namespace RacingGame.Tests.Rendering;

/// <summary>Runs the renderer on the real GPU with a hidden window. Every validation message fails the test.</summary>
public sealed class RendererTests
{
    private readonly ConcurrentQueue<string> validationMessages = new();

    private IWindow window = null!;
    private VulkanDevice device = null!;
    private Renderer renderer = null!;

    [SetUp]
    public void SetUp()
    {
        validationMessages.Clear();

        window = Window.Create(WindowOptions.DefaultVulkan with
        {
            Size = new Vector2D<int>(320, 180),
            IsVisible = false
        });
        window.Initialize();

        device = new VulkanDevice(window.VkSurface!, validationMessages.Enqueue);
        renderer = new Renderer(device, (uint)window.FramebufferSize.X, (uint)window.FramebufferSize.Y);
    }

    [TearDown]
    public void TearDown()
    {
        renderer.Dispose();
        device.Dispose();
        window.Dispose();

        Assert.That(validationMessages, Is.Empty);
    }

    [Test]
    public void FramesDoNotAllocate()
    {
        const int warmUpFrames = 10;
        const int measuredFrames = 100;

        RenderFrames(warmUpFrames);

        var before = GC.GetAllocatedBytesForCurrentThread();
        var renderedFrames = RenderFrames(measuredFrames);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.That(renderedFrames, Is.EqualTo(measuredFrames));
        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void RenderingContinuesAfterEveryResize()
    {
        for (var i = 1; i <= 10; i++)
        {
            window.Size = new Vector2D<int>(320 + i * 16, 180 + i * 9);

            // The first frame may only notice the new size.
            RenderFrames(1);

            Assert.That(RenderFrames(5), Is.EqualTo(5));
        }
    }

    [Test]
    public void SwapchainCannotBeResizedWhileRecording()
    {
        using var otherWindow = Window.Create(WindowOptions.DefaultVulkan with { IsVisible = false });
        otherWindow.Initialize();
        using var otherDevice = new VulkanDevice(otherWindow.VkSurface!);
        using var swapchain = otherDevice.CreateSwapchain(320, 180);

        Assert.That(otherDevice.TryBeginFrame(swapchain, out _), Is.True);
        Assert.That(() => swapchain.Resize(640, 360), Throws.InvalidOperationException);
        Assert.That(() => otherDevice.TryBeginFrame(swapchain, out _), Throws.InvalidOperationException);
    }

    private int RenderFrames(int count)
    {
        var rendered = 0;

        for (var i = 0; i < count; i++)
        {
            window.DoEvents();
            var size = window.FramebufferSize;

            if (renderer.Render((uint)size.X, (uint)size.Y))
            {
                rendered++;
            }
        }

        return rendered;
    }
}
