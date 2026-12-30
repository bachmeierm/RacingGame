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

    // Scraping is the noise of countless grains between these frequencies in Hz, and the sheet metal that they shake.
    private const float LowestGrinding = 700f;
    private const float HighestGrinding = 5200f;
    private const float GrindingStrength = 0.75f;
    private const float RumbleFrequency = 190f;
    private const float RumbleStrength = 3.2f;

    // The metal catches and slips again without a rhythm. Faster scraping chatters faster, in Hz.
    private const float SlowestChatter = 18f;
    private const float FastestChatter = 75f;
    private const float ChatterStrength = 1.7f;

    // Now and then, an edge breaks off. The number per second, and the decay in seconds.
    private const float CracksPerSecond = 45f;
    private const float CrackDecay = 0.004f;
    private const float CrackStrength = 1.6f;

    // Parts that burst and fall, much longer after hard impacts.
    private const float ShatterStrength = 1.3f;
    private const float MinShatterDecay = 0.03f;
    private const float MaxShatterDecay = 0.28f;
    private const float ShatterFrequency = 3200f;

    private const float FollowRate = 40f;
    private const float MinScrape = 0.001f;

    private readonly Trigger strike = new();
    private readonly float grindingLowAmount = LowPass.GetAmount(LowestGrinding);
    private readonly float grindingHighAmount = LowPass.GetAmount(HighestGrinding);
    private readonly float rumbleAmount = LowPass.GetAmount(RumbleFrequency);
    private readonly float crackDecay = MathF.Exp(-1f / (CrackDecay * AudioDevice.SampleRate));
    private readonly Resonator[] resonators = new Resonator[Modes.Length];
    private volatile float targetScrape;
    private Noise noise = new(0x6C078965);
    private LowPass shatterFilter;
    private LowPass grindingLow;
    private LowPass grindingHigh;
    private LowPass rumble;
    private LowPass chatter;
    private float scrape;
    private float crack;
    private float shatter;
    private float shatterDecay = 1f;

    public BodySynthesizer()
    {
        for (var i = 0; i < Modes.Length; i++)
        {
            resonators[i].Tune(Modes[i].Frequency, Modes[i].Decay);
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
    /// <param name="strength">From 0 to 1.</param>
    private float Grind(float white, float strength)
    {
        var chatterFrequency = float.Lerp(SlowestChatter, FastestChatter, strength);
        var chatterAmount = LowPass.GetAmount(chatterFrequency);

        // Slow noise is very quiet, because it averages many values. The factor makes up for it.
        var slow = chatter.Filter(noise.Next(), chatterAmount) / MathF.Sqrt(chatterAmount);
        var grip = MathF.Min(MathF.Abs(slow) * ChatterStrength, 1.5f);

        // A random value from -1 to 1 is above the limit as often as needed.
        if (noise.Next() > 1f - 2f * CracksPerSecond * strength / AudioDevice.SampleRate)
        {
            crack = CrackStrength;
        }

        crack *= crackDecay;
        var band = grindingHigh.Filter(white, grindingHighAmount);
        band -= grindingLow.Filter(band, grindingLowAmount);
        var low = rumble.Filter(white, rumbleAmount) * RumbleStrength;

        return (band * (grip + crack) * GrindingStrength + low * grip) * strength;
    }
}
