using System.Numerics;
using NUnit.Framework;
using RacingGame.RHI;

namespace RacingGame.Tests.RHI;

/// <summary>Drives the RHI directly with frames that only clear the back buffer and run custom commands.</summary>
public abstract class DeviceFixture : GpuFixture
{
    protected Swapchain Swapchain { get; private set; } = null!;

    [SetUp]
    public void CreateSwapchain()
    {
        Swapchain = Device.CreateSwapchain((uint)Window.FramebufferSize.X, (uint)Window.FramebufferSize.Y);
    }

    [TearDown]
    public void DestroySwapchain()
    {
        Swapchain.Dispose();
    }

    protected CommandList BeginFrame(out TextureHandle backBuffer)
    {
        // Assert.That would allocate in every frame and distort allocation tests.
        if (!Device.TryBeginFrame(Swapchain, out var frame))
        {
            throw new InvalidOperationException("The swapchain does not match the window.");
        }

        backBuffer = frame.BackBuffer;
        frame.Commands.Transition(backBuffer, ResourceState.Undefined, ResourceState.ColorTarget);
        frame.Commands.BeginRendering(new ColorAttachment(backBuffer, Vector4.Zero));

        return frame.Commands;
    }

    protected void EndFrame(CommandList commands, TextureHandle backBuffer)
    {
        commands.EndRendering();
        commands.Transition(backBuffer, ResourceState.ColorTarget, ResourceState.Present);
        Device.EndFrame();
    }
}
