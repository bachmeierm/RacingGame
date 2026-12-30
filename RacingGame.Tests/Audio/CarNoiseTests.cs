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
    public void ABackfireIsShort()
    {
        var exhaust = new ExhaustSynthesizer();
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.2f)), Is.Zero);

        exhaust.Pop(1f);
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.05f)), Is.GreaterThan(0.1f));
        Render(exhaust, seconds: 0.5f);
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void TheBoostBurnsLikeAFlameAndEndsWithAHiss()
    {
        var exhaust = new ExhaustSynthesizer { Boost = 1f };
        Render(exhaust, seconds: 1f);
        var sound = Render(exhaust, seconds: 0.3f);
        Assert.That(GetLoudness(sound), Is.GreaterThan(0.1f));
        Assert.That(GetPeak(sound).Strength, Is.LessThan(0.4f * GetLoudness(sound)), "The whine stays quiet.");

        exhaust.Boost = 0f;
        Render(exhaust, seconds: 0.05f);
        var hiss = Render(exhaust, seconds: 0.2f);
        Assert.That(GetLoudness(hiss), Is.GreaterThan(0.05f));
        Assert.That(GetPeak(hiss).Strength, Is.LessThan(0.4f * GetLoudness(hiss)), "It is noise, not a tone.");
        Assert.That(GetBrightness(hiss), Is.GreaterThan(2f * GetBrightness(sound)));

        Render(exhaust, seconds: 2f);
        Assert.That(GetLoudness(Render(exhaust, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void ScrapingIsSteadyAndDoesNotRing()
    {
        var body = new BodySynthesizer { Scrape = 1f };
        Render(body, seconds: 0.5f);
        var sound = Render(body, seconds: 0.4f);
        Assert.That(GetLoudness(sound), Is.GreaterThan(0.1f));
        Assert.That(GetPeak(sound).Strength, Is.LessThan(0.2f * GetLoudness(sound)));

        // Pauses between the grains would sound like crackling.
        var parts = sound.Chunk(480).Select(part => GetLoudness(part)).Order().ToArray();
        Assert.That(parts[parts.Length * 9 / 10], Is.LessThan(1.6f * parts[parts.Length / 10]));

        // A bell goes on.
        body.Scrape = 0f;
        Render(body, seconds: 0.15f);
        Assert.That(GetLoudness(Render(body, seconds: 0.1f)), Is.LessThan(0.01f * GetLoudness(sound)));
    }

    [Test]
    public void AnImpactDoesNotRing()
    {
        // Weak, because the parts that fall after a hard impact cover everything else.
        var body = new BodySynthesizer();
        body.Strike(0.2f);
        var start = GetLoudness(Render(body, seconds: 0.05f));
        Render(body, seconds: 0.2f);
        Assert.That(GetPeak(Render(body, seconds: 0.1f), lowest: 700f).Strength, Is.LessThan(0.01f * start));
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
    public void GlassIsBrighterAndTinklesLongerThanWood()
    {
        var debris = new DebrisSynthesizer();
        Assert.That(GetLoudness(Render(debris, seconds: 0.2f)), Is.Zero);

        debris.SnapWood(1f);
        var wood = Render(debris, seconds: 0.1f);
        Render(debris, seconds: 0.4f);
        Assert.That(GetLoudness(wood), Is.GreaterThan(0.1f));
        Assert.That(GetLoudness(Render(debris, seconds: 0.1f)), Is.LessThan(0.02f * GetLoudness(wood)));
        Render(debris, seconds: 1f);

        debris.ShatterGlass(1f);
        var glass = Render(debris, seconds: 0.1f);
        Render(debris, seconds: 0.2f);
        Assert.That(GetLoudness(glass), Is.GreaterThan(0.1f));
        Assert.That(GetBrightness(glass), Is.GreaterThan(2f * GetBrightness(wood)));
        Assert.That(GetLoudness(Render(debris, seconds: 0.2f)), Is.GreaterThan(0.01f));

        Render(debris, seconds: 5f);
        Assert.That(GetLoudness(Render(debris, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void ATurboWhistlesHigherTheFasterItTurnsAndBlowsOffOnce()
    {
        var turbo = new TurboSynthesizer();
        Assert.That(GetLoudness(Render(turbo, seconds: 0.2f)), Is.LessThan(Silence));

        turbo.Spool = 0.5f;
        Render(turbo, seconds: 0.5f);
        var slow = Render(turbo, seconds: 0.3f);
        turbo.Spool = 1f;
        Render(turbo, seconds: 0.5f);
        var fast = Render(turbo, seconds: 0.3f);
        Assert.That(GetLoudness(fast), Is.GreaterThan(1.5f * GetLoudness(slow)));
        Assert.That(GetBrightness(fast), Is.GreaterThan(1.2f * GetBrightness(slow)));

        turbo.Spool = 0f;
        Render(turbo, seconds: 0.5f);
        turbo.BlowOff(1f);
        Assert.That(GetLoudness(Render(turbo, seconds: 0.1f)), Is.GreaterThan(0.05f));
        Render(turbo, seconds: 1.5f);
        Assert.That(GetLoudness(Render(turbo, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void TheCameraOfTheWorkshopArrivesWithItsOwnSound()
    {
        var arrivals = Enum.GetValues<LatchSound>().Select(RenderArrival).ToArray();
        Assert.That(arrivals.Select(arrival => GetLoudness(arrival)), Is.All.GreaterThan(0.01f));

        // Air is the brightest, steel the dullest.
        Assert.That(GetBrightness(arrivals[(int)LatchSound.Air]),
            Is.GreaterThan(1.2f * GetBrightness(arrivals[(int)LatchSound.Hiss])));
        Assert.That(GetBrightness(arrivals[(int)LatchSound.Hiss]),
            Is.GreaterThan(1.2f * GetBrightness(arrivals[(int)LatchSound.Metal])));
    }

    [Test]
    public void ANewMovementReplacesTheOldOne()
    {
        var menu = new WorkshopSynthesizer();
        menu.Move(LatchSound.Air);
        Render(menu, seconds: 0.2f);
        menu.Move(LatchSound.Metal);
        Render(menu, seconds: 0.26f);
        var both = Render(menu, seconds: 0.1f);

        Assert.That(
            GetBrightness(both),
            Is.EqualTo(GetBrightness(RenderArrival(LatchSound.Metal))).Within(25).Percent);
    }

    [Test]
    public void ThePurchaseEndsAndTheMenuIsSilentWithoutInput()
    {
        var menu = new WorkshopSynthesizer();
        Assert.That(GetLoudness(Render(menu, seconds: 0.2f)), Is.LessThan(Silence));

        menu.Refuse();
        Assert.That(GetLoudness(Render(menu, seconds: 0.2f)), Is.GreaterThan(0.05f));
        Render(menu, seconds: 0.2f);

        menu.Buy();
        Assert.That(GetLoudness(Render(menu, seconds: 0.4f)), Is.GreaterThan(0.02f));
        Assert.That(GetLoudness(Render(menu, seconds: 0.4f)), Is.GreaterThan(0.05f));
        Render(menu, seconds: 1.5f);
        Assert.That(GetLoudness(Render(menu, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void TheEntranceRisesStrikesAndEnds()
    {
        var entrance = new EntranceSynthesizer();
        Assert.That(GetLoudness(Render(entrance, seconds: 0.2f)), Is.LessThan(Silence));

        entrance.Rise(duration: 2f);
        var early = GetLoudness(Render(entrance, seconds: 0.5f));
        Render(entrance, seconds: 1f);
        Assert.That(GetLoudness(Render(entrance, seconds: 0.5f)), Is.GreaterThan(early * 3f));

        entrance.Strike();
        Assert.That(GetLoudness(Render(entrance, seconds: 0.2f)), Is.GreaterThan(0.1f));
        Render(entrance, seconds: 1f);
        Assert.That(GetLoudness(Render(entrance, seconds: 1f)), Is.GreaterThan(Silence * 2f), "The heart beats.");

        entrance.Stop();
        Render(entrance, seconds: 4f);
        Assert.That(GetLoudness(Render(entrance, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void AGateIsOnlyHeardWhileItMoves()
    {
        var gate = new GateSynthesizer();
        Assert.That(GetLoudness(Render(gate, seconds: 0.2f)), Is.LessThan(Silence));

        gate.Movement = 1f;
        Render(gate, seconds: 0.2f);
        Assert.That(GetLoudness(Render(gate, seconds: 0.5f)), Is.GreaterThan(0.02f));

        gate.Movement = 0f;
        Render(gate, seconds: 0.6f);
        Assert.That(GetLoudness(Render(gate, seconds: 0.2f)), Is.LessThan(Silence));
    }

    [Test]
    public void EverythingStaysWithinTheLimitsWithoutAllocating()
    {
        var tires = new TireSynthesizer { Slip = 1f, Speed = 120f, Looseness = 0.5f };
        var wind = new WindSynthesizer { Speed = 150f };
        var exhaust = new ExhaustSynthesizer { Boost = 1f };
        var body = new BodySynthesizer { Scrape = 1f };
        var turbo = new TurboSynthesizer { Spool = 1f };
        var gate = new GateSynthesizer { Movement = 1f };
        var menu = new WorkshopSynthesizer();
        var entrance = new EntranceSynthesizer();
        var debris = new DebrisSynthesizer();
        ISynthesizer[] all = [tires, wind, exhaust, body, turbo, gate, menu, entrance, debris];
        var samples = new float[512];
        var loudest = 0f;
        var before = Allocations.StartMeasuring();

        for (var i = 0; i < 300; i++)
        {
            exhaust.Pop(1f);
            body.Strike(1f);

            if (i % 40 == 0)
            {
                turbo.BlowOff(1f);
                menu.Move((LatchSound)(i / 40 % 3));
                menu.Buy();
                menu.Refuse();
                debris.ShatterGlass(1f);
                debris.SnapWood(1f);
                entrance.Strike();
            }

            if (i % 80 == 0)
            {
                entrance.Rise(duration: 0.3f);
            }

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

    /// <returns>The moment in which the camera arrives.</returns>
    private static float[] RenderArrival(LatchSound latch)
    {
        var menu = new WorkshopSynthesizer();
        menu.Move(latch);
        Render(menu, seconds: 0.26f);

        return Render(menu, seconds: 0.1f);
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
