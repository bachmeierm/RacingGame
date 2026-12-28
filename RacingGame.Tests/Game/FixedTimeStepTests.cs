using NUnit.Framework;

namespace RacingGame.Tests.Game;

public sealed class FixedTimeStepTests
{
    [Test]
    public void StepsFollowTheElapsedTimeAtAnyFrameRate([Values(30, 59, 144, 1000)] int framesPerSecond)
    {
        var time = new FixedTimeStep(1.0 / 240.0);
        var steps = 0;

        for (var i = 0; i < framesPerSecond * 10; i++)
        {
            steps += time.Advance(1.0 / framesPerSecond);

            Assert.That(time.InterpolationAmount, Is.InRange(0f, 1f));
        }

        Assert.That(steps, Is.EqualTo(2400).Within(1));
    }

    [Test]
    public void InterpolationAmountIsTheRestOfTheTime()
    {
        var time = new FixedTimeStep(0.25);

        Assert.That(time.Advance(0.625), Is.EqualTo(2));
        Assert.That(time.InterpolationAmount, Is.EqualTo(0.5f));
    }
}
