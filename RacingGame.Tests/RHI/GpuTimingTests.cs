using NUnit.Framework;
using RacingGame.RHI;

namespace RacingGame.Tests.RHI;

public sealed class GpuTimingTests : DeviceFixture
{
    [Test]
    public void WrongUseIsRejected()
    {
        var commands = BeginFrame(out var backBuffer);

        Assert.That(() => commands.EndTiming(0), Throws.InvalidOperationException);
        Assert.That(() => commands.BeginTiming(CommandList.MaxTimedPasses), Throws.InstanceOf<ArgumentException>());

        commands.BeginTiming(0);
        Assert.That(() => commands.BeginTiming(0), Throws.InvalidOperationException);

        // An unfinished measurement must not break the following frames.
        EndFrame(commands, backBuffer);
        RenderFrames();
        Assert.That(Device.GetPassTime(0), Is.Zero);
    }

    private void RenderFrames()
    {
        // More than the frames in flight, so that the result is known.
        for (var i = 0; i < 4; i++)
        {
            var commands = BeginFrame(out var backBuffer);
            EndFrame(commands, backBuffer);
        }
    }
}
