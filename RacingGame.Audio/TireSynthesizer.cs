namespace RacingGame.Audio;

/// <summary>Lets tires squeal, roll on asphalt and throw up gravel.</summary>
/// <remarks>The properties may be set by another thread than the one that renders.</remarks>
public sealed class TireSynthesizer : ISynthesizer
{
    // The rubber of the wheels swings at slightly different frequencies in Hz.
    private static readonly float[] SquealFrequencies = [720f, 865f, 1130f];

    // Faster slipping squeals higher by up to this share, and the pitch never stands still.
    private const float SlipPitch = 0.25f;
    private const float PitchVariation = 0.09f;
    private const float PitchVariationFrequency = 7f;
    private const float SquealDecay = 0.012f;
    private const float SquealStrength = 0.022f;
    private const float RubbingStrength = 0.3f;
    private const float RubbingFrequency = 1800f;

    private const float RollStrength = 0.9f;
    private const float RollFrequency = 420f;

    // At this speed in m/s, rolling is as loud as possible.
    private const float FullRollSpeed = 70f;

    // Stones for each meter, and how long each one is heard.
    private const float StonesPerMeter = 9f;
    private const float StoneDecay = 0.0025f;
    private const float StoneStrength = 0.9f;
    private const float GravelStrength = 0.7f;
    private const float GravelFrequency = 2600f;

    private const float FollowRate = 30f;

    private readonly Resonator[] squeals = new Resonator[SquealFrequencies.Length];

    private volatile float targetSlip;
    private volatile float targetLooseness;
    private volatile float speed;

    private Noise noise = new(0x9E3779B9);
    private LowPass rubbing;
    private LowPass rolling;
    private LowPass gravel;
    private LowPass wander;
    private float slip;
    private float looseness;
    private float stone;

    /// <summary>How strongly the tires slide on asphalt, from 0 to 1.</summary>
    public float Slip
    {
        set => targetSlip = value;
    }

    /// <summary>The share of the tires on loose ground, from 0 to 1.</summary>
    public float Looseness
    {
        set => targetLooseness = value;
    }

    /// <summary>The speed over the ground in m/s, or 0 in the air.</summary>
    public float Speed
    {
        set => speed = value;
    }

    public void Render(Span<float> samples)
    {
        var duration = (float)samples.Length / AudioDevice.SampleRate;
        var follow = 1f - MathF.Exp(-FollowRate * duration);
        var (startSlip, startLooseness) = (slip, looseness);
        slip += (targetSlip - slip) * follow;
        looseness += (targetLooseness - looseness) * follow;

        var variation = wander.Filter(noise.Next(), MathF.Min(MathF.Tau * PitchVariationFrequency * duration, 1f));

        for (var i = 0; i < squeals.Length; i++)
        {
            var pitch = 1f + slip * SlipPitch + variation * PitchVariation * (i + 1);
            squeals[i].Tune(SquealFrequencies[i] * pitch, SquealDecay);
        }

        var currentSpeed = speed;
        var rollVolume = RollStrength * MathF.Min(currentSpeed / FullRollSpeed, 1f);
        var stoneChance = StonesPerMeter * currentSpeed / AudioDevice.SampleRate;
        var stoneDecay = MathF.Exp(-1f / (StoneDecay * AudioDevice.SampleRate));
        var rubbingAmount = LowPass.GetAmount(RubbingFrequency);
        var rollAmount = LowPass.GetAmount(RollFrequency);
        var gravelAmount = LowPass.GetAmount(GravelFrequency);

        for (var i = 0; i < samples.Length; i++)
        {
            var share = (i + 1f) / samples.Length;
            var currentSlip = float.Lerp(startSlip, slip, share);
            var currentLooseness = float.Lerp(startLooseness, looseness, share);
            var white = noise.Next();

            var squeal = rubbing.Filter(white, rubbingAmount) * RubbingStrength * currentSlip;

            foreach (ref var resonator in squeals.AsSpan())
            {
                squeal += resonator.Advance(white * SquealStrength * currentSlip);
            }

            if (MathF.Abs(noise.Next()) < stoneChance * currentLooseness)
            {
                stone = StoneStrength * MathF.Abs(white);
            }

            stone *= stoneDecay;
            var ground = gravel.Filter(white, gravelAmount) * (GravelStrength * rollVolume + stone) * currentLooseness;
            var roll = rolling.Filter(white, rollAmount) * rollVolume * (1f - currentLooseness);
            samples[i] = MathF.Tanh(squeal * (1f - currentLooseness) + ground + roll);
        }
    }
}
