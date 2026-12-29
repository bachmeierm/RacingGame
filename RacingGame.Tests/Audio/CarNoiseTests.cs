using NUnit.Framework;
using RacingGame.Audio;
using static RacingGame.Tests.Audio.SoundAnalysis;

namespace RacingGame.Tests.Audio;

public sealed class CarNoiseTests
{
    private const float Silence = 0.0005f;

    [Test]
    public void OnlySlidingTiresSqueal()
    {
        var tires = new TireSynthesizer { Speed = 30f };
        var rolling = Render(tires, seconds: 0.5f);
        tires.Slip = 1f;
        Render(tires, seconds: 0.3f);
        var sliding = Render(tires, seconds: 0.5f);

        Assert.That(GetLoudness(rolling), Is.GreaterThan(Silence));
        Assert.That(GetLoudness(sliding), Is.GreaterThan(3f * GetLoudness(rolling)));
    }

    [Test]
    public void GravelIsBrighterThanAsphaltAndAStandingCarIsSilent()
    {
        var tires = new TireSynthesizer { Speed = 25f };
        var asphalt = Render(tires, seconds: 0.5f);
        tires.Looseness = 1f;
        Render(tires, seconds: 0.3f);
        var gravel = Render(tires, seconds: 0.5f);
        Assert.That(GetBrightness(gravel), Is.GreaterThan(2f * GetBrightness(asphalt)));

        tires.Speed = 0f;
        Render(tires, seconds: 0.3f);
        Assert.That(GetLoudness(Render(tires, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void TheSirenRisesAndIsSilentWhenItIsOff()
    {
        var siren = new SirenSynthesizer();
        Assert.That(GetLoudness(Render(siren, seconds: 0.2f)), Is.LessThan(Silence));

        siren.IsOn = true;
        var low = Render(siren, seconds: 0.3f);
        Render(siren, seconds: 0.65f);
        var high = Render(siren, seconds: 0.3f);
        Assert.That(GetLoudness(low), Is.GreaterThan(Silence));
        Assert.That(GetBrightness(high), Is.GreaterThan(1.3f * GetBrightness(low)));

        siren.IsOn = false;
        Render(siren, seconds: 0.2f);
        Assert.That(GetLoudness(Render(siren, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void TheRadioIsOnlyHeardDuringACall()
    {
        var radio = new RadioSynthesizer();
        Assert.That(GetLoudness(Render(radio, seconds: 0.2f)), Is.LessThan(Silence));

        radio.Call();
        Assert.That(GetLoudness(Render(radio, seconds: 0.3f)), Is.GreaterThan(Silence));
        Assert.That(GetLoudness(Render(radio, seconds: 1f)), Is.GreaterThan(Silence));

        Render(radio, seconds: 0.6f);
        Assert.That(GetLoudness(Render(radio, seconds: 0.3f)), Is.LessThan(Silence));
    }

    [Test]
    public void WindGetsLouderAndBrighterWithTheSpeed()
    {
        var wind = new WindSynthesizer();
        Assert.That(GetLoudness(Render(wind, seconds: 0.5f)), Is.LessThan(Silence));

        var slow = RenderWind(speed: 25f);
        var fast = RenderWind(speed: 80f);
        Assert.That(GetLoudness(slow), Is.GreaterThan(Silence));
        Assert.That(GetLoudness(fast), Is.GreaterThan(3f * GetLoudness(slow)));
        Assert.That(GetBrightness(fast), Is.GreaterThan(GetBrightness(slow)));
    }

    [Test]
    public void ABackfireIsShortAndTheBoostLastsUntilItStops()
    {
        var exhaust = new ExhaustSynthesizer();
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.2f)), Is.Zero);

        exhaust.Pop(1f);
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.05f)), Is.GreaterThan(0.1f));
        Render(exhaust, seconds: 0.5f);
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.2f)), Is.LessThan(Silence));

        exhaust.Boost = 1f;
        Render(exhaust, seconds: 1f);
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.2f)), Is.GreaterThan(0.1f));

        exhaust.Boost = 0f;
        Render(exhaust, seconds: 0.1f);
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void HarderImpactsAreLouderAndLastLonger()
    {
        var (weakStart, weakEnd) = RenderImpact(0.2f);
        var (hardStart, hardEnd) = RenderImpact(1f);

        Assert.That(hardStart, Is.GreaterThan(2f * weakStart));
        Assert.That(hardEnd, Is.GreaterThan(4f * weakEnd));
    }

    [Test]
    public void OfSeveralImpactsAtOnceTheHardestIsHeard()
    {
        var body = new BodySynthesizer();
        body.Strike(0.1f);
        body.Strike(1f);
        body.Strike(0.1f);

        Assert.That(GetLoudness(Render(body, seconds: 0.1f)), Is.EqualTo(RenderImpact(1f).Start).Within(1).Percent);
    }

    [Test]
    public void EverythingStaysWithinTheLimitsWithoutAllocating()
    {
        var tires = new TireSynthesizer { Slip = 1f, Speed = 120f, Looseness = 0.5f };
        var wind = new WindSynthesizer { Speed = 150f };
        var exhaust = new ExhaustSynthesizer { Boost = 1f };
        var body = new BodySynthesizer { Scrape = 1f };
        ISynthesizer[] all = [tires, wind, exhaust, body];
        var samples = new float[512];
        var loudest = 0f;
        var before = Allocations.StartMeasuring();

        for (var i = 0; i < 300; i++)
        {
            exhaust.Pop(1f);
            body.Strike(1f);

            foreach (var synthesizer in all)
            {
                synthesizer.Render(samples);

                foreach (var sample in samples)
                {
                    // Math.Max also keeps NaN.
                    loudest = Math.Max(loudest, MathF.Abs(sample));
                }
            }
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        Assert.That(loudest, Is.InRange(0.5f, 1f));
    }

    private static float[] RenderWind(float speed)
    {
        var wind = new WindSynthesizer { Speed = speed };
        Render(wind, seconds: 1f);

        return Render(wind, seconds: 1f);
    }

    private static (float Start, float End) RenderImpact(float strength)
    {
        var body = new BodySynthesizer();
        body.Strike(strength);
        var start = GetLoudness(Render(body, seconds: 0.1f));
        Render(body, seconds: 0.2f);

        return (start, GetLoudness(Render(body, seconds: 0.1f)));
    }
}
