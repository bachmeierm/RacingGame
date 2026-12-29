namespace RacingGame.Audio;

/// <summary>Creates white noise. Only one thread may use it.</summary>
internal struct Noise(uint seed)
{
    // Xorshift never leaves 0.
    private uint state = seed == 0 ? 1 : seed;

    /// <returns>A random value from -1 to 1.</returns>
    public float Next()
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;

        return (int)state * (1f / int.MaxValue);
    }
}
