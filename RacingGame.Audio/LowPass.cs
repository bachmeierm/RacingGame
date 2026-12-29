namespace RacingGame.Audio;

/// <summary>Removes the frequencies above a limit.</summary>
internal struct LowPass
{
    private float value;

    /// <returns>The amount for <see cref="Filter"/> that belongs to a frequency in Hz.</returns>
    public static float GetAmount(float frequency) => 1f - MathF.Exp(-MathF.Tau * frequency / AudioDevice.SampleRate);

    public float Filter(float sample, float amount)
    {
        value += (sample - value) * amount;
        return value;
    }
}
