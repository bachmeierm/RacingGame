namespace RacingGame.Audio;

/// <summary>Lets a turbo whistle and blow off its pressure when the throttle closes.</summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class TurboSynthesizer : ISynthesizer
{
    private const float SampleTime = 1f / AudioDevice.SampleRate;

    private const float LowestWhistle = 1500f;
    private const float HighestWhistle = 6200f;
    private const float WhistleStrength = 0.1f;

    // A second, slightly different tone makes the whistle live.
    private const float SecondTone = 1.012f;
    private const float AirStrength = 0.05f;
    private const float AirLowest = 3000f;

    private const float BlowOffDecay = 0.16f;
    private const float BlowOffStrength = 0.85f;
    private const float BlowOffFrequency = 5200f;
    private const float FlutterFrequency = 27f;

    // How quickly the sound follows the turbo in 1/s.
    private const float FollowRate = 25f;

    private readonly Trigger blowOff = new();
    private volatile float targetSpool;
    private Noise noise = new(0x3C6EF372);
    private LowPass airLow;
    private LowPass blowFilter;
    private float spool;
    private float blow;
    private float phase;
    private float secondPhase;
    private float flutterTime;

    /// <summary>The speed of the turbo from 0 to 1.</summary>
    public float Spool
    {
        set => targetSpool = value;
    }

    /// <param name="strength">The pressure that escapes, from 0 to 1.</param>
    public void BlowOff(float strength) => blowOff.Pull(strength);

    public void Render(Span<float> samples)
    {
        var strength = blowOff.Take();

        if (strength > 0f)
        {
            blow = strength;
            flutterTime = 0f;
        }

        var airAmount = LowPass.GetAmount(AirLowest);
        var blowAmount = LowPass.GetAmount(BlowOffFrequency * MathF.Max(blow, 0.2f));
        var blowDecay = MathF.Exp(-SampleTime / BlowOffDecay);

        foreach (ref var sample in samples)
        {
            spool += (targetSpool - spool) * FollowRate * SampleTime;
            var frequency = float.Lerp(LowestWhistle, HighestWhistle, spool);
            phase = (phase + frequency * SampleTime) % 1f;
            secondPhase = (secondPhase + frequency * SecondTone * SampleTime) % 1f;
            flutterTime += SampleTime;

            var white = noise.Next();
            var whistle = MathF.Sin(phase * MathF.Tau) + MathF.Sin(secondPhase * MathF.Tau);
            var air = white - airLow.Filter(white, airAmount);
            var flutter = 0.6f + 0.4f * MathF.Cos(flutterTime * MathF.Tau * FlutterFrequency);
            var escaping = blowFilter.Filter(white, blowAmount) * blow * flutter * BlowOffStrength;

            sample = MathF.Tanh((whistle * WhistleStrength + air * AirStrength) * spool * spool + escaping);
            blow *= blowDecay;
        }
    }
}
