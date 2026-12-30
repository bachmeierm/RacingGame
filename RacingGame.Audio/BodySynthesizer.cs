namespace RacingGame.Audio;

/// <summary>Lets the metal of a car crash and scrape.</summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class BodySynthesizer : ISynthesizer
{
    // Sheet metal swings at many frequencies that do not fit together. The bright ones have to fade quickly, otherwise a
    // car sounds like a bell. Frequency in Hz, decay in seconds, strength.
    private static readonly (float Frequency, float Decay, float Strength)[] Modes =
    [
        (62f, 0.09f, 1f),
        (143f, 0.12f, 0.5f),
        (387f, 0.09f, 0.2f),
        (811f, 0.05f, 0.14f),
        (1370f, 0.035f, 0.12f),
        (2290f, 0.025f, 0.1f),
        (3610f, 0.02f, 0.08f)
    ];

    // Scraping is a steady screech: the metal sticks and slips again many times per second. The rate wanders all the
    // time and no two slips take equally long, otherwise it would be a tone. In Hz.
    private const float LowestSlip = 170f;
    private const float HighestSlip = 420f;
    private const float SecondSlip = 1.63f;
    private const float SlipWander = 0.3f;
    private const float WanderFrequency = 5f;
    private const float SlipJitter = 0.5f;
    private const float SlipStrength = 0.2f;

    // The grit between both surfaces, above this frequency in Hz.
    private const float LowestGrit = 900f;
    private const float HighestGrit = 9000f;
    private const float GritStrength = 0.65f;

    // The pressure on the metal changes a little, but never lets go. Otherwise, it would crackle.
    private const float PressureFrequency = 9f;
    private const float PressureChange = 0.25f;

    private const float RumbleFrequency = 150f;
    private const float RumbleStrength = 1.6f;
    private const float ScrapeStrength = 0.8f;

    // The panels color the screech, but swing far too shortly to ring. Frequency in Hz, decay in seconds, strength.
    private static readonly (float Frequency, float Decay, float Strength)[] Panels =
    [
        (640f, 0.0022f, 0.03f),
        (1180f, 0.0018f, 0.045f),
        (2150f, 0.0014f, 0.07f),
        (3700f, 0.001f, 0.1f)
    ];

    // Parts that burst and fall, much longer after hard impacts.
    private const float ShatterStrength = 1.3f;
    private const float MinShatterDecay = 0.03f;
    private const float MaxShatterDecay = 0.28f;
    private const float ShatterFrequency = 3200f;

    private const float FollowRate = 40f;
    private const float MinScrape = 0.001f;

    private readonly Trigger strike = new();
    private readonly float gritLowAmount = LowPass.GetAmount(LowestGrit);
    private readonly float gritHighAmount = LowPass.GetAmount(HighestGrit);
    private readonly float rumbleAmount = LowPass.GetAmount(RumbleFrequency);
    private readonly float pressureAmount = LowPass.GetAmount(PressureFrequency);
    private readonly Resonator[] panels = new Resonator[Panels.Length];
    private readonly Resonator[] resonators = new Resonator[Modes.Length];
    private volatile float targetScrape;
    private Noise noise = new(0x6C078965);
    private LowPass shatterFilter;
    private StickSlip slip = new(0x1B873593);
    private StickSlip secondSlip = new(0x5BD1E995);
    private LowPass gritLow;
    private LowPass gritHigh;
    private LowPass rumble;
    private LowPass pressure;
    private float scrape;
    private float shatter;
    private float shatterDecay = 1f;

    public BodySynthesizer()
    {
        for (var i = 0; i < Modes.Length; i++)
        {
            resonators[i].Tune(Modes[i].Frequency, Modes[i].Decay);
        }

        for (var i = 0; i < Panels.Length; i++)
        {
            panels[i].Tune(Panels[i].Frequency, Panels[i].Decay);
        }
    }

    /// <summary>How strongly the body scrapes along something, from 0 to 1.</summary>
    public float Scrape
    {
        set => targetScrape = value;
    }

    /// <param name="strength">From 0 to 1.</param>
    public void Strike(float strength) => strike.Pull(strength);

    public void Render(Span<float> samples)
    {
        var strength = strike.Take();

        if (strength > 0f)
        {
            shatter = MathF.Max(shatter, strength * ShatterStrength);
            var time = float.Lerp(MinShatterDecay, MaxShatterDecay, strength);
            shatterDecay = MathF.Exp(-1f / (time * AudioDevice.SampleRate));
        }

        var startScrape = scrape;
        scrape += (targetScrape - scrape) * (1f - MathF.Exp(-FollowRate * samples.Length / AudioDevice.SampleRate));
        var shatterAmount = LowPass.GetAmount(ShatterFrequency);

        for (var i = 0; i < samples.Length; i++)
        {
            var white = noise.Next();
            var currentScrape = float.Lerp(startScrape, scrape, (i + 1f) / samples.Length);
            var sum = shatterFilter.Filter(white, shatterAmount) * shatter;

            // Everything below would only turn silence into silence.
            if (currentScrape > MinScrape)
            {
                sum += Grind(white, currentScrape);
            }

            for (var mode = 0; mode < resonators.Length; mode++)
            {
                sum += resonators[mode].Advance(strength * Modes[mode].Strength);
            }

            samples[i] = MathF.Tanh(sum);
            shatter *= shatterDecay;
            strength = 0f;
        }
    }

    /// <param name="white">White noise.</param>
    /// <param name="strength">How fast the metal scrapes, from 0 to 1.</param>
    private float Grind(float white, float strength)
    {
        var rate = float.Lerp(LowestSlip, HighestSlip, strength);
        var screech = slip.Advance(rate) + secondSlip.Advance(rate * SecondSlip);
        var grit = gritHigh.Filter(white, gritHighAmount);
        grit -= gritLow.Filter(grit, gritLowAmount);

        var excitation = screech * SlipStrength + grit;
        var sum = grit * GritStrength + rumble.Filter(white, rumbleAmount) * RumbleStrength;

        for (var i = 0; i < panels.Length; i++)
        {
            sum += panels[i].Advance(excitation * Panels[i].Strength);
        }

        // Slow noise is very quiet, because it averages many values. The root makes up for it.
        var slow = pressure.Filter(white, pressureAmount) / MathF.Sqrt(pressureAmount);

        return sum * (1f + Math.Clamp(slow, -1f, 1f) * PressureChange) * strength * ScrapeStrength;
    }

    /// <summary>A saw tooth whose teeth all have different lengths.</summary>
    private struct StickSlip(uint seed)
    {
        private readonly float wanderAmount = LowPass.GetAmount(WanderFrequency);
        private Noise noise = new(seed);
        private LowPass wander;
        private float phase;
        private float jitter = 1f;

        /// <param name="rate">The slips per second.</param>
        /// <returns>The tension of the metal from -1 to 1.</returns>
        public float Advance(float rate)
        {
            var slow = wander.Filter(noise.Next(), wanderAmount) / MathF.Sqrt(wanderAmount);
            phase += rate * jitter * (1f + Math.Clamp(slow, -1f, 1f) * SlipWander) / AudioDevice.SampleRate;

            if (phase >= 1f)
            {
                phase -= 1f;
                jitter = 1f + noise.Next() * SlipJitter;
            }

            return 2f * phase - 1f;
        }
    }
}
