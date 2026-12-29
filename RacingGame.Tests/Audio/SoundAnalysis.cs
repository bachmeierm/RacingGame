using RacingGame.Audio;

namespace RacingGame.Tests.Audio;

/// <summary>Turns calculated sounds into numbers that tests can compare.</summary>
internal static class SoundAnalysis
{
    private const int BufferSize = 512;

    /// <returns>What the synthesizer plays during the next time.</returns>
    public static float[] Render(ISynthesizer synthesizer, float seconds)
    {
        var samples = new float[(int)(seconds * AudioDevice.SampleRate) / BufferSize * BufferSize];

        for (var start = 0; start < samples.Length; start += BufferSize)
        {
            synthesizer.Render(samples.AsSpan(start, BufferSize));
        }

        return samples;
    }

    public static float GetLoudness(ReadOnlySpan<float> samples)
    {
        var sum = 0f;

        foreach (var sample in samples)
        {
            sum += sample * sample;
        }

        return MathF.Sqrt(sum / samples.Length);
    }

    /// <returns>How quickly the pressure changes compared to its size.</returns>
    public static float GetBrightness(float[] samples)
    {
        var changes = samples.Zip(samples.Skip(1), (first, second) => second - first).ToArray();
        return GetLoudness(changes) / GetLoudness(samples);
    }

    /// <returns>The amplitude of a single frequency in Hz.</returns>
    public static float GetStrength(float[] samples, float frequency)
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
