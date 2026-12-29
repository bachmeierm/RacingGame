using NUnit.Framework;

namespace RacingGame.Tests.Game;

public sealed class FrameClockTests
{
    private const float DisplayInterval = 1f / 144f;

    // Measured on Windows with a display of 144 Hz.
    private static readonly float[] UnevenTimes = [0.0035f, 0.0105f, 0.0031f, 0.0107f];

    [Test]
    public void UnevenFramesAdvanceTheGameEvenly()
    {
        var clock = new FrameClock();
        var average = UnevenTimes.Average();
        Run(clock, frames: 200);

        for (var i = 0; i < 200; i++)
        {
            Assert.That(clock.Advance(UnevenTimes[i % UnevenTimes.Length]), Is.EqualTo(average).Within(0.0005f));
        }
    }

    [Test]
    public void TheGameKeepsUpWithRealTime()
    {
        var clock = new FrameClock();
        var random = new Random(1);
        var measured = 0.0;
        var advanced = 0.0;

        for (var i = 0; i < 10000; i++)
        {
            var time = 0.004f + 0.02f * random.NextSingle();
            measured += time;
            advanced += clock.Advance(time);
        }

        Assert.That(advanced, Is.EqualTo(measured).Within(0.05));
    }

    [Test]
    public void ALongFrameIsCaughtUpWithoutAJump()
    {
        var clock = new FrameClock();

        for (var i = 0; i < 100; i++)
        {
            clock.Advance(DisplayInterval);
        }

        var advanced = clock.Advance(0.05f);
        Assert.That(advanced, Is.LessThan(2f * DisplayInterval));

        for (var i = 0; i < 300; i++)
        {
            var next = clock.Advance(DisplayInterval);
            Assert.That(next, Is.GreaterThan(0f).And.LessThan(2f * DisplayInterval));
            advanced += next;
        }

        Assert.That(advanced, Is.EqualTo(0.05f + 300 * DisplayInterval).Within(0.001f));
    }

    [Test]
    public void ALowerFrameRateIsFollowed()
    {
        var clock = new FrameClock();
        Run(clock, frames: 200);

        for (var i = 0; i < 90; i++)
        {
            clock.Advance(1f / 60f);
        }

        Assert.That(clock.Advance(1f / 60f), Is.EqualTo(1f / 60f).Within(0.001f));
    }

    private static void Run(FrameClock clock, int frames)
    {
        for (var i = 0; i < frames; i++)
        {
            clock.Advance(UnevenTimes[i % UnevenTimes.Length]);
        }
    }
}
