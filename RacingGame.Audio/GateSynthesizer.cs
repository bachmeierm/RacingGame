namespace RacingGame.Audio;

/// <summary>A rolling gate: its slats rattle over the guide rails while it moves.</summary>
/// <remarks>The members may be used by another thread than the one that renders.</remarks>
public sealed class GateSynthesizer : ISynthesizer
{
    private const float SlatsPerSecond = 19f;
    private const float SlatStrength = 0.2f;
    private const float RumbleFrequency = 240f;
    private const float RumbleStrength = 1.2f;

    // How quickly the sound follows the gate in 1/s.
    private const float FollowRate = 30f;

    private volatile float targetMovement;
    private Noise noise = new(0x7F4A7C15);
    private LowPass rumble;
    private Resonator low;
    private Resonator high;
    private float movement;
    private float slatProgress;

    public GateSynthesizer()
    {
        low.Tune(frequency: 318f, decayTime: 0.05f);
        high.Tune(frequency: 1270f, decayTime: 0.035f);
    }

    /// <summary>How quickly the gate moves, from 0 to 1.</summary>
    public float Movement
    {
        set => targetMovement = value;
    }

    public void Render(Span<float> samples)
    {
        const float sampleTime = 1f / AudioDevice.SampleRate;
        var rumbleAmount = LowPass.GetAmount(RumbleFrequency);

        foreach (ref var sample in samples)
        {
            movement += (targetMovement - movement) * FollowRate * sampleTime;
            slatProgress += SlatsPerSecond * movement * sampleTime;
            var blow = 0f;

            if (slatProgress >= 1f)
            {
                slatProgress -= 1f;
                blow = SlatStrength * movement * (1f + 0.5f * noise.Next());
            }

            var rolling = rumble.Filter(noise.Next(), rumbleAmount) * RumbleStrength * movement;
            sample = MathF.Tanh(rolling + low.Advance(blow) + high.Advance(blow * 0.6f));
        }
    }
}
