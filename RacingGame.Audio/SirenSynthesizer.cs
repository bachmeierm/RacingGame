namespace RacingGame.Audio;

/// <summary>A siren that rises and falls. It fades in and out quickly, so that it does not click.</summary>
/// <remarks>The property may be set by another thread than the one that renders.</remarks>
public sealed class SirenSynthesizer : ISynthesizer
{
    private const float LowFrequency = 620f;
    private const float HighFrequency = 1350f;

    // The time from one low tone to the next in seconds.
    private const float Period = 2.2f;

    // The loudness of the overtones, which turn the clean tone into a horn.
    private const float SecondTone = 0.45f;
    private const float ThirdTone = 0.3f;
    private const float Strength = 0.5f;

    private const float FadeTime = 0.08f;

    private volatile bool isOn;
    private float volume;
    private float phase;
    private float sweep;

    public bool IsOn
    {
        set => isOn = value;
    }

    public void Render(Span<float> samples)
    {
        const float sampleTime = 1f / AudioDevice.SampleRate;
        var target = isOn ? Strength : 0f;

        if (volume == 0f && target == 0f)
        {
            samples.Clear();
            sweep = 0f;
            return;
        }

        foreach (ref var sample in samples)
        {
            const float maxChange = Strength * sampleTime / FadeTime;
            volume += Math.Clamp(target - volume, -maxChange, maxChange);
            sweep = (sweep + sampleTime / Period) % 1f;
            var height = 0.5f - 0.5f * MathF.Cos(sweep * MathF.Tau);
            phase = (phase + float.Lerp(LowFrequency, HighFrequency, height) * sampleTime) % 1f;

            var angle = phase * MathF.Tau;
            var tone = MathF.Sin(angle) + SecondTone * MathF.Sin(2f * angle) + ThirdTone * MathF.Sin(3f * angle);
            sample = MathF.Tanh(tone) * volume;
        }
    }
}
