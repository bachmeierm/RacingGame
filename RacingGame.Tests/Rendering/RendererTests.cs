using NUnit.Framework;
using RacingGame.Rendering;
using Silk.NET.Maths;

namespace RacingGame.Tests.Rendering;

public sealed class RendererTests : GpuFixture
{
    private Renderer renderer = null!;

    [SetUp]
    public void SetUp()
    {
        renderer = new Renderer(Device, (uint)Window.FramebufferSize.X, (uint)Window.FramebufferSize.Y);
    }

    [TearDown]
    public void TearDown()
    {
        renderer.Dispose();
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
            Window.Size = new Vector2D<int>(320 + i * 16, 180 + i * 9);

            // The first frame may only notice the new size.
            RenderFrames(1);

            Assert.That(RenderFrames(5), Is.EqualTo(5));
        }
    }

    private int RenderFrames(int count)
    {
        var rendered = 0;

        for (var i = 0; i < count; i++)
        {
            Window.DoEvents();
            var size = Window.FramebufferSize;

            if (renderer.Render((uint)size.X, (uint)size.Y))
            {
                rendered++;
            }
        }

        return rendered;
    }
}
