namespace RacingGame.Audio;

/// <summary>Lets the boost roar and the exhaust backfire.</summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class ExhaustSynthesizer : ISynthesizer
{
    private const float RoarFrequency = 260f;
    private const float RoarStrength = 3.2f;
    private const float HissFrequency = 5000f;
    private const float HissStrength = 0.35f;

    // The flame flutters.
    private const float FlutterFrequency = 28f;
    private const float FlutterAmount = 0.5f;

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
    private LowPass roar;
    private LowPass hiss;
    private LowPass flutter;
    private float boost;
    private float crack;

    public ExhaustSynthesizer()
    {
        thump.Tune(ThumpFrequency, ThumpDecay);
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
        var roarAmount = LowPass.GetAmount(RoarFrequency);
        var hissAmount = LowPass.GetAmount(HissFrequency);
        var flutterAmount = LowPass.GetAmount(FlutterFrequency);
        var startBoost = boost;
        boost = targetBoost;

        for (var i = 0; i < samples.Length; i++)
        {
            var white = noise.Next();
            var currentBoost = float.Lerp(startBoost, boost, (i + 1f) / samples.Length);

            // Slow noise is very quiet, because it averages many values.
            var flutters = 1f + Math.Clamp(flutter.Filter(noise.Next(), flutterAmount) * 15f, -1f, 1f) * FlutterAmount;
            var bright = hiss.Filter(white, hissAmount);
            var flame = roar.Filter(white, roarAmount) * RoarStrength * flutters + bright * HissStrength;

            samples[i] = MathF.Tanh(flame * currentBoost + bright * crack + thump.Advance(impulse));
            crack *= crackDecay;
            impulse = 0f;
        }
    }
}
