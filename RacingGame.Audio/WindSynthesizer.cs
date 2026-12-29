namespace RacingGame.Audio;

/// <summary>Lets the air rush past the camera.</summary>
/// <remarks>The property may be set by another thread than the one that renders.</remarks>
public sealed class WindSynthesizer : ISynthesizer
{
    // At this speed in m/s, the wind is as loud as possible.
    private const float FullSpeed = 95f;

    private const float SlowFrequency = 180f;
    private const float FastFrequency = 1500f;
    private const float Strength = 1.6f;

    // Gusts change the loudness by this share.
    private const float GustAmount = 0.35f;
    private const float GustFrequency = 1.2f;
    private const float FollowRate = 8f;

    private volatile float targetSpeed;
    private Noise noise = new(0x51ED270B);
    private LowPass first;
    private LowPass second;
    private LowPass gust;
    private float speed;

    /// <summary>The speed of the air in m/s.</summary>
    public float Speed
    {
        set => targetSpeed = value;
    }

    public void Render(Span<float> samples)
    {
        var duration = (float)samples.Length / AudioDevice.SampleRate;
        var startVolume = GetVolume();
        speed += (targetSpeed - speed) * (1f - MathF.Exp(-FollowRate * duration));
        var endVolume = GetVolume();
        var share = MathF.Min(speed / FullSpeed, 1f);
        var amount = LowPass.GetAmount(float.Lerp(SlowFrequency, FastFrequency, share));
        var gustAmount = LowPass.GetAmount(GustFrequency);

        for (var i = 0; i < samples.Length; i++)
        {
            var white = noise.Next();

            // Slow noise is very quiet, because it averages many values.
            var gusts = Math.Clamp(gust.Filter(noise.Next(), gustAmount) * 100f, -1f, 1f);
            var volume = float.Lerp(startVolume, endVolume, (i + 1f) / samples.Length);
            samples[i] = MathF.Tanh(
                second.Filter(first.Filter(white, amount), amount) * volume * (1f + gusts * GustAmount));
        }
    }

    private float GetVolume()
    {
        var share = MathF.Min(speed / FullSpeed, 1f);
        return Strength * share * share;
    }
}
