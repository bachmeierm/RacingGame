namespace RacingGame.Audio;

/// <summary>The call of a police radio: two beeps, then a voice that nobody can understand through the noise.</summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class RadioSynthesizer : ISynthesizer
{
    // In seconds.
    private const float CallTime = 1.7f;
    private const float BeepTime = 0.09f;
    private const float BeepSpacing = 0.14f;
    private const float VoiceStart = 0.34f;
    private const float FadeTime = 0.01f;

    private const float BeepFrequency = 1150f;
    private const float BeepStrength = 0.4f;

    // A voice is a buzz whose pitch and loudness change with every syllable.
    private const float SyllablesPerSecond = 5.5f;
    private const float VoicePitch = 125f;
    private const float PitchRange = 0.35f;
    private const float VoiceStrength = 1.4f;

    // The narrow band of a cheap loudspeaker.
    private const float LowestFrequency = 450f;
    private const float HighestFrequency = 2600f;
    private const float NoiseStrength = 0.3f;

    private readonly Trigger call = new();
    private Noise noise = new(0x1B873593);
    private LowPass low;
    private LowPass high;
    private float time = float.PositiveInfinity;
    private float beepPhase;
    private float voicePhase;
    private float pitch = VoicePitch;
    private int syllable;

    /// <summary>Starts a call.</summary>
    public void Call() => call.Pull(1f);

    public void Render(Span<float> samples)
    {
        const float sampleTime = 1f / AudioDevice.SampleRate;

        if (call.Take() > 0f)
        {
            time = 0f;
            syllable = -1;
        }

        if (time >= CallTime)
        {
            samples.Clear();
            return;
        }

        var lowAmount = LowPass.GetAmount(LowestFrequency);
        var highAmount = LowPass.GetAmount(HighestFrequency);

        foreach (ref var sample in samples)
        {
            time += sampleTime;
            var raw = noise.Next() * NoiseStrength + GetVoice(sampleTime);
            var narrow = high.Filter(raw, highAmount);
            narrow -= low.Filter(narrow, lowAmount);

            sample = MathF.Tanh(narrow * GetEnvelope(time, VoiceStart, CallTime) + GetBeep(sampleTime));
        }
    }

    /// <returns>A value that rises to 1 after the start and falls to 0 before the end.</returns>
    private static float GetEnvelope(float time, float start, float end) =>
        Math.Clamp(MathF.Min(time - start, end - time) / FadeTime, 0f, 1f);

    private float GetBeep(float sampleTime)
    {
        beepPhase = (beepPhase + BeepFrequency * sampleTime) % 1f;
        var envelope = GetEnvelope(time, 0f, BeepTime) + GetEnvelope(time, BeepSpacing, BeepSpacing + BeepTime);

        return MathF.Sin(beepPhase * MathF.Tau) * envelope * BeepStrength;
    }

    private float GetVoice(float sampleTime)
    {
        var progress = MathF.Max(time - VoiceStart, 0f) * SyllablesPerSecond;

        if ((int)progress != syllable)
        {
            syllable = (int)progress;
            pitch = VoicePitch * (1f + PitchRange * noise.Next());
        }

        voicePhase = (voicePhase + pitch * sampleTime) % 1f;
        var loudness = MathF.Sin((progress - syllable) * MathF.PI);

        return (voicePhase * 2f - 1f) * loudness * VoiceStrength;
    }
}
