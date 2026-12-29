namespace RacingGame.Audio;

/// <summary>Calculates the sound of one thing. The audio thread calls it, so it must not block or allocate.</summary>
public interface ISynthesizer
{
    /// <summary>Continues the sound without a gap.</summary>
    /// <param name="samples">
    /// Receives values from -1 to 1, <see cref="AudioDevice.SampleRate"/> of them for each second.
    /// </param>
    void Render(Span<float> samples);
}
