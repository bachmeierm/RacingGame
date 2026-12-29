namespace RacingGame.Audio;

/// <summary>Lets the metal of a car crash and scrape.</summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class BodySynthesizer : ISynthesizer
{
    // Sheet metal swings at many frequencies that do not fit together. Frequency in Hz, decay in seconds, strength.
    private static readonly (float Frequency, float Decay, float Strength)[] Modes =
    [
        (62f, 0.09f, 1f),
        (143f, 0.12f, 0.5f),
        (387f, 0.16f, 0.2f),
        (811f, 0.2f, 0.12f),
        (1370f, 0.17f, 0.09f),
        (2290f, 0.12f, 0.07f),
        (3610f, 0.08f, 0.05f)
    ];

    // Scraping excites only the bright modes from this one on.
    private const int FirstScrapeMode = 3;
    private const float ScrapeStrength = 0.13f;
    private const float ScrapeNoise = 0.07f;

    // Parts that burst and fall, much longer after hard impacts.
    private const float ShatterStrength = 1.3f;
    private const float MinShatterDecay = 0.03f;
    private const float MaxShatterDecay = 0.28f;
    private const float ShatterFrequency = 3200f;

    private const float FollowRate = 40f;

    private readonly Trigger strike = new();
    private readonly Resonator[] resonators = new Resonator[Modes.Length];
    private volatile float targetScrape;
    private Noise noise = new(0x6C078965);
    private LowPass shatterFilter;
    private float scrape;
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
            var sum = shatterFilter.Filter(white, shatterAmount) * shatter + white * currentScrape * ScrapeNoise;

            for (var mode = 0; mode < resonators.Length; mode++)
            {
                var excitation = strength * Modes[mode].Strength;

                if (mode >= FirstScrapeMode)
                {
                    excitation += white * currentScrape * ScrapeStrength * Modes[mode].Strength;
                }

                sum += resonators[mode].Advance(excitation);
            }

            samples[i] = MathF.Tanh(sum);
            shatter *= shatterDecay;
            strength = 0f;
        }
    }
}
