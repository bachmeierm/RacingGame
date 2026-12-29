namespace RacingGame.Audio;

/// <summary>Swings at one frequency when it is excited, and fades away afterwards.</summary>
internal struct Resonator
{
    private float real;
    private float imaginary;
    private float cosine;
    private float sine;

    /// <summary>Can be changed while it swings.</summary>
    /// <param name="frequency">In Hz.</param>
    /// <param name="decayTime">The time in seconds until about a third is left.</param>
    public void Tune(float frequency, float decayTime)
    {
        var decay = MathF.Exp(-1f / (decayTime * AudioDevice.SampleRate));
        var (newSine, newCosine) = MathF.SinCos(MathF.Tau * frequency / AudioDevice.SampleRate);
        cosine = newCosine * decay;
        sine = newSine * decay;
    }

    /// <param name="excitation">Pushes the resonator.</param>
    /// <returns>Its current deflection.</returns>
    public float Advance(float excitation)
    {
        var next = real * cosine - imaginary * sine + excitation;
        imaginary = real * sine + imaginary * cosine;
        real = next;

        return imaginary;
    }
}
