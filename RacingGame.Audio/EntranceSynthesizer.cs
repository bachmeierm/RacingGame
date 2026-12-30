namespace RacingGame.Audio;

/// <summary>
/// The entrance of Mara: a dark tone that rises while she comes, a blow when she stops, then a heartbeat.
/// </summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class EntranceSynthesizer : ISynthesizer
{
    // All times in seconds, all frequencies in Hz.
    private const float SampleTime = 1f / AudioDevice.SampleRate;

    // Two saws that are slightly out of tune, and a third one a minor third above them.
    private const float LowestTone = 41.2f;
    private const float Detuning = 1.011f;
    private const float MinorThird = 1.189f;

    // How the tone opens while it rises.
    private const float DarkCutoff = 90f;
    private const float BrightCutoff = 1500f;
    private const float RiseStrength = 0.4f;

    private const float BlowStrength = 1.2f;
    private const float BlowNoiseDecay = 0.16f;
    private const float BlowNoiseStrength = 0.5f;

    private const float BeatInterval = 0.8f;
    private const float SecondBeat = 0.22f;
    private const float FirstBeatStrength = 0.55f;
    private const float SecondBeatStrength = 0.35f;

    // Fades out quickly at the end, without a click.
    private const float FadeRate = 9f;

    private readonly Trigger rise = new();
    private readonly Trigger strike = new();
    private readonly Trigger stop = new();
    private Resonator bass;
    private Resonator deepBass;
    private LowPass firstFilter;
    private LowPass secondFilter;
    private LowPass blowFilter;
    private Noise noise = new(0x2F6E2B1);
    private float lowPhase;
    private float detunedPhase;
    private float thirdPhase;
    private float riseTime;
    private float beatTime;
    private float blowNoise;
    private float level;
    private bool isRising;
    private bool isBeating;

    public EntranceSynthesizer()
    {
        bass.Tune(frequency: 52f, decayTime: 0.28f);
        deepBass.Tune(frequency: 33f, decayTime: 0.6f);
    }

    /// <summary>She comes.</summary>
    /// <param name="duration">The time until she stops.</param>
    public void Rise(float duration) => rise.Pull(duration);

    /// <summary>She stands.</summary>
    public void Strike() => strike.Pull(1f);

    /// <summary>The entrance is over, or was skipped.</summary>
    public void Stop() => stop.Pull(1f);

    public void Render(Span<float> samples)
    {
        if (rise.Take() is > 0f and var duration)
        {
            (isRising, isBeating, riseTime, level) = (true, false, duration, 0f);
        }

        var blow = 0f;

        if (strike.Take() > 0f)
        {
            (isRising, isBeating, beatTime) = (false, true, 0f);
            blow = BlowStrength;
            blowNoise = 1f;
        }

        if (stop.Take() > 0f)
        {
            (isRising, isBeating) = (false, false);
        }

        var cutoff = LowPass.GetAmount(DarkCutoff + (BrightCutoff - DarkCutoff) * level * level * level);
        var blowAmount = LowPass.GetAmount(900f);
        var fade = MathF.Exp(-FadeRate * SampleTime);
        var blowFade = MathF.Exp(-SampleTime / BlowNoiseDecay);

        foreach (ref var sample in samples)
        {
            level = isRising ? MathF.Min(level + SampleTime / riseTime, 1f) : level * fade;
            var tone = GetSaw(ref lowPhase, LowestTone) + GetSaw(ref detunedPhase, LowestTone * Detuning) +
                       GetSaw(ref thirdPhase, LowestTone * MinorThird) * 0.6f;
            tone = secondFilter.Filter(firstFilter.Filter(tone, cutoff), cutoff);

            blow += isBeating ? AdvanceBeat() : 0f;
            var boom = bass.Advance(blow) + deepBass.Advance(blow * 0.8f);
            blow = 0f;
            blowNoise *= blowFade;
            var crash = blowFilter.Filter(noise.Next(), blowAmount) * blowNoise * BlowNoiseStrength;

            sample = MathF.Tanh(tone * level * RiseStrength + boom + crash);
        }
    }

    private static float GetSaw(ref float phase, float frequency)
    {
        phase = (phase + frequency * SampleTime) % 1f;
        return phase * 2f - 1f;
    }

    /// <returns>The strength of a beat that begins now, otherwise 0.</returns>
    private float AdvanceBeat()
    {
        var before = beatTime;
        beatTime += SampleTime;

        if (before < BeatInterval && beatTime >= BeatInterval)
        {
            beatTime = 0f;
            return FirstBeatStrength;
        }

        return before < SecondBeat && beatTime >= SecondBeat ? SecondBeatStrength : 0f;
    }
}
