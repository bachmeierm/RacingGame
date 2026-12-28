using NUnit.Framework;

namespace RacingGame.Tests.Game;

public sealed class SlowMotionTests
{
    private const float FrameTime = 0.01f;

    private static readonly SlowMotionSettings Settings = new() { Speed = 0.25f, Duration = 1f, FadeDuration = 0.5f };

    [Test]
    public void TimeSlowsDownAndSmoothlyReturnsToNormal()
    {
        var slowMotion = new SlowMotion(Settings);
        Assert.That(slowMotion.Advance(FrameTime), Is.EqualTo(FrameTime));

        slowMotion.Start();
        var before = Settings.Speed;

        for (var i = 0; i < 200; i++)
        {
            var speed = slowMotion.Advance(FrameTime) / FrameTime;
            Assert.That(speed, i < 95 ? Is.EqualTo(Settings.Speed).Within(0.001f) : Is.GreaterThanOrEqualTo(before));
            Assert.That(speed - before, Is.LessThan(0.05f));
            before = speed;
        }

        Assert.That(before, Is.EqualTo(1f));
    }

    [Test]
    public void FurtherImpactsDoNotProlongIt()
    {
        var slowMotion = new SlowMotion(Settings);

        // One and a half seconds of real time.
        for (var i = 0; i < 152; i++)
        {
            if (i < 150)
            {
                slowMotion.Start();
            }

            slowMotion.Advance(FrameTime);
        }

        Assert.That(slowMotion.Advance(FrameTime), Is.EqualTo(FrameTime));
    }

    [Test]
    public void StoppingReturnsToNormalImmediately()
    {
        var slowMotion = new SlowMotion(Settings);
        slowMotion.Start();
        slowMotion.Advance(FrameTime);

        slowMotion.Stop();

        Assert.That(slowMotion.Advance(FrameTime), Is.EqualTo(FrameTime));
    }

    [Test]
    public void SpeedOneTurnsItOff()
    {
        var slowMotion = new SlowMotion(Settings with { Speed = 1f });
        slowMotion.Start();

        for (var i = 0; i < 200; i++)
        {
            Assert.That(slowMotion.Advance(FrameTime), Is.EqualTo(FrameTime));
        }
    }
}
