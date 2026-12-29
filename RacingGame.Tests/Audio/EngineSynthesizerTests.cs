using NUnit.Framework;
using RacingGame.Audio;
using static RacingGame.Tests.Audio.SoundAnalysis;

namespace RacingGame.Tests.Audio;

public sealed class EngineSynthesizerTests
{
    private const float RadiansPerSecondPerRpm = MathF.Tau / 60f;

    [Test]
    public void TheSoundFollowsTheCombustionsOfAV8([Values(1200f, 3000f, 6000f)] float rpm)
    {
        var tone = CreateTone() with { Rumble = 0f, Unevenness = 0f, Roughness = 0f };
        var samples = Render(tone, rpm, load: 1f, seconds: 1f);

        // Four combustions for each turn.
        var combustions = rpm / 60f * 4f;
        var expected = GetStrength(samples, combustions);

        // Between the harmonics of a half turn, there must be almost nothing.
        Assert.That(expected, Is.GreaterThan(5f * GetStrength(samples, combustions * 1.06f)));
        Assert.That(expected, Is.GreaterThan(5f * GetStrength(samples, combustions * 0.94f)));
    }

    [Test]
    public void TheRumbleAddsABeatBelowTheCombustions()
    {
        var tone = CreateTone() with { Unevenness = 0f, Roughness = 0f };

        // Both rows alternate in a pattern of two turns, whose strongest part swings three times.
        const float beat = 1.5f * 2400f / 60f;

        Assert.That(
            GetStrength(Render(tone with { Rumble = 0.8f }, 2400f, load: 0f, seconds: 1f), beat),
            Is.GreaterThan(1.5f * GetStrength(Render(tone with { Rumble = 0f }, 2400f, 0f, 1f), beat)));
    }

    [Test]
    public void FullThrottleIsLouderAndBrighter()
    {
        var coasting = Render(CreateTone(), 4000f, load: 0f, seconds: 0.5f);
        var fullLoad = Render(CreateTone(), 4000f, load: 1f, seconds: 0.5f);

        Assert.That(GetLoudness(fullLoad), Is.GreaterThan(1.5f * GetLoudness(coasting)));
        Assert.That(GetBrightness(fullLoad), Is.GreaterThan(1.3f * GetBrightness(coasting)));
    }

    [Test]
    public void EverySettingStaysAudibleAndFinite(
        [Values(900f, 7500f)] float rpm,
        [Values(0f, 1f)] float load,
        [Values(0.5f, 6f)] float exhaustLength,
        [Values(0f, 1f)] float amount)
    {
        var tone = CreateTone() with
        {
            ExhaustLength = exhaustLength,
            Roughness = amount,
            Unevenness = amount,
            Rumble = amount
        };
        var samples = Render(tone, rpm, load, seconds: 0.5f);

        Assert.That(samples.All(sample => MathF.Abs(sample) <= 1f));
        Assert.That(GetLoudness(samples), Is.GreaterThan(0.01f));

        // Without a constant pressure.
        Assert.That(samples.Average(), Is.EqualTo(0f).Within(0.05f));
    }

    [Test]
    public void ChangesOfThePedalDoNotClickOrAllocate()
    {
        var engine = new EngineSynthesizer(CreateTone(), 3000f * RadiansPerSecondPerRpm);
        var samples = new float[512];
        var last = 0f;
        var before = Allocations.StartMeasuring();

        for (var i = 0; i < 200; i++)
        {
            engine.Load = i / 10 % 2;
            engine.Speed = (3000f + i / 10 % 3 * 1500f) * RadiansPerSecondPerRpm;
            engine.Render(samples);

            // Between two buffers, the sound continues without a jump.
            if (i > 0 && MathF.Abs(samples[0] - last) > 0.35f)
            {
                Assert.Fail($"It jumps by {MathF.Abs(samples[0] - last)} at buffer {i}.");
            }

            last = samples[^1];
        }

        Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
    }

    private static EngineTone CreateTone() => TestData.SoundSettings.GetPlayerTone();

    private static float[] Render(EngineTone tone, float rpm, float load, float seconds)
    {
        var engine = new EngineSynthesizer(tone, rpm * RadiansPerSecondPerRpm) { Load = load };

        // Until the throttle and the pipes have settled.
        SoundAnalysis.Render(engine, seconds: 0.4f);

        return SoundAnalysis.Render(engine, seconds);
    }
}
