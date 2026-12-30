namespace RacingGame.Audio;

/// <summary>
/// Lets the boost ignite, burn like a gas burner over a quiet whine and escape with a hiss, and the exhaust backfire.
/// </summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class ExhaustSynthesizer : ISynthesizer
{
    // The pressure builds up at this rate in 1/s, and the whine rises with it, in Hz.
    private const float PressureRate = 5f;
    private const float LowestWhine = 420f;
    private const float HighestWhine = 1750f;
    private const float WhineStrength = 0.05f;

    // A second, slightly different tone and one an octave above make the whine live.
    private const float SecondTone = 1.008f;
    private const float OctaveStrength = 0.45f;

    // The push that is felt more than heard, in Hz.
    private const float PushFrequency = 68f;
    private const float PushStrength = 0.14f;

    // The flame roars where the pipe swings along, very shortly, so that it is no tone. In Hz and seconds.
    private const float RoarFrequency = 430f;
    private const float RoarDecay = 0.0016f;
    private const float RoarStrength = 0.07f;

    // The gas streams out between these frequencies in Hz.
    private const float LowestJet = 1500f;
    private const float HighestJet = 4200f;
    private const float JetStrength = 0.32f;

    // The flame flutters a little, in Hz.
    private const float FlutterFrequency = 14f;
    private const float FlutterAmount = 0.3f;

    // The gas ignites with a thump.
    private const float IgnitionStrength = 0.55f;

    // The rest of the pressure escapes at the end. The hiss gets duller, in Hz.
    private const float ReleaseDecay = 0.22f;
    private const float ReleaseStrength = 0.75f;
    private const float ReleaseLowest = 1800f;
    private const float ReleaseHighest = 9000f;
    private const float SilentRelease = 0.0001f;

    // The boost has started above the upper value and ended below the lower one.
    private const float BurningBoost = 0.6f;
    private const float EndedBoost = 0.4f;

    private const float CrackFrequency = 5000f;

    // A pop is a crack that turns into a thump.
    private const float CrackDecay = 0.018f;
    private const float CrackStrength = 1.1f;
    private const float ThumpFrequency = 85f;
    private const float ThumpDecay = 0.05f;
    private const float ThumpStrength = 0.9f;

    private readonly Trigger pop = new();
    private volatile float targetBoost;
    private Noise noise = new(0x2545F491);
    private Resonator thump;
    private Resonator roar;
    private LowPass jetLow;
    private LowPass jetHigh;
    private LowPass flutter;
    private LowPass crackFilter;
    private LowPass releaseLow;
    private LowPass releaseHigh;
    private float boost;
    private float pressure;
    private float release;
    private float phase;
    private float secondPhase;
    private float pushPhase;
    private bool isBurning;
    private float crack;

    public ExhaustSynthesizer()
    {
        thump.Tune(ThumpFrequency, ThumpDecay);
        roar.Tune(RoarFrequency, RoarDecay);
    }

    /// <summary>The strength of the flames, from 0 to 1.</summary>
    public float Boost
    {
        set => targetBoost = value;
    }

    /// <param name="strength">From 0 to 1.</param>
    public void Pop(float strength) => pop.Pull(strength);

    public void Render(Span<float> samples)
    {
        var strength = pop.Take();
        crack += strength * CrackStrength;
        var impulse = strength * ThumpStrength;

        var crackDecay = MathF.Exp(-1f / (CrackDecay * AudioDevice.SampleRate));
        var crackAmount = LowPass.GetAmount(CrackFrequency);
        var jetLowAmount = LowPass.GetAmount(LowestJet);
        var jetHighAmount = LowPass.GetAmount(HighestJet);
        var flutterAmount = LowPass.GetAmount(FlutterFrequency);
        var startBoost = boost;
        boost = targetBoost;

        if (DetectIgnition())
        {
            impulse += IgnitionStrength;
        }

        var releaseDecay = MathF.Exp(-1f / (ReleaseDecay * AudioDevice.SampleRate));
        var releaseLowAmount = LowPass.GetAmount(ReleaseLowest);
        var releaseHighAmount = LowPass.GetAmount(float.Lerp(ReleaseLowest, ReleaseHighest, MathF.Min(release, 1f)));

        for (var i = 0; i < samples.Length; i++)
        {
            var white = noise.Next();
            var currentBoost = float.Lerp(startBoost, boost, (i + 1f) / samples.Length);
            pressure += (currentBoost - pressure) * PressureRate / AudioDevice.SampleRate;
            var jet = jetHigh.Filter(white, jetHighAmount);
            jet -= jetLow.Filter(jet, jetLowAmount);

            // Slow noise is very quiet, because it averages many values. The root makes up for it.
            var slow = flutter.Filter(noise.Next(), flutterAmount) / MathF.Sqrt(flutterAmount);
            var flame = (roar.Advance(white * RoarStrength) + jet * JetStrength) *
                        (1f + Math.Clamp(slow, -1f, 1f) * FlutterAmount);
            var injection = InjectPressure() + flame;

            var escaping = releaseHigh.Filter(white, releaseHighAmount);
            escaping -= releaseLow.Filter(escaping, releaseLowAmount);
            var bright = crackFilter.Filter(white, crackAmount);

            samples[i] = MathF.Tanh(
                injection * currentBoost + escaping * release * ReleaseStrength +
                bright * crack + thump.Advance(impulse));
            crack *= crackDecay;
            release = release > SilentRelease ? release * releaseDecay : 0f;
            impulse = 0f;
        }
    }

    /// <summary>Also lets the pressure escape when the boost ends.</summary>
    /// <returns>True if the boost has just started.</returns>
    private bool DetectIgnition()
    {
        var wasBurning = isBurning;

        if (isBurning && boost < EndedBoost)
        {
            isBurning = false;
            release = MathF.Max(release, pressure);
        }
        else if (boost > BurningBoost)
        {
            isBurning = true;
        }

        return isBurning && !wasBurning;
    }

    /// <returns>The tones of the boost at its current pressure.</returns>
    private float InjectPressure()
    {
        var step = float.Lerp(LowestWhine, HighestWhine, pressure) / AudioDevice.SampleRate;
        phase = (phase + step) % 1f;
        secondPhase = (secondPhase + step * SecondTone) % 1f;
        pushPhase = (pushPhase + PushFrequency / AudioDevice.SampleRate) % 1f;

        var whine = MathF.Sin(phase * MathF.Tau) + MathF.Sin(secondPhase * MathF.Tau) +
                    MathF.Sin(2f * phase * MathF.Tau) * OctaveStrength;

        return whine * WhineStrength * pressure + MathF.Sin(pushPhase * MathF.Tau) * PushStrength;
    }
}
