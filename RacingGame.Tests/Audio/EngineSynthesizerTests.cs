using NUnit.Framework;
using RacingGame.Audio;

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

    private static EngineTone CreateTone() => TestData.SoundSettings.GetEngineTone();

    private static float[] Render(EngineTone tone, float rpm, float load, float seconds)
    {
        var engine = new EngineSynthesizer(tone, rpm * RadiansPerSecondPerRpm) { Load = load };
        var buffer = new float[512];

        // Until the throttle and the pipes have settled.
        for (var i = 0; i < 40; i++)
        {
            engine.Render(buffer);
        }

        var samples = new float[(int)(seconds * AudioDevice.SampleRate)];

        for (var start = 0; start < samples.Length; start += buffer.Length)
        {
            engine.Render(samples.AsSpan(start, Math.Min(buffer.Length, samples.Length - start)));
        }

        return samples;
    }

    private static float GetLoudness(float[] samples) => MathF.Sqrt(samples.Average(sample => sample * sample));

    /// <returns>How quickly the pressure changes compared to its size.</returns>
    private static float GetBrightness(float[] samples)
    {
        var changes = samples.Zip(samples.Skip(1), (first, second) => second - first).ToArray();
        return GetLoudness(changes) / GetLoudness(samples);
    }

    /// <returns>The amplitude of a single frequency in Hz.</returns>
    private static float GetStrength(float[] samples, float frequency)
    {
        var (real, imaginary) = (0d, 0d);

        for (var i = 0; i < samples.Length; i++)
        {
            // The window keeps neighboring frequencies apart.
            var window = 0.5 - 0.5 * Math.Cos(Math.Tau * i / samples.Length);
            var (sine, cosine) = Math.SinCos(Math.Tau * frequency * i / AudioDevice.SampleRate);
            real += samples[i] * window * cosine;
            imaginary += samples[i] * window * sine;
        }

        return (float)(4 * Math.Sqrt(real * real + imaginary * imaginary) / samples.Length);
    }
}
