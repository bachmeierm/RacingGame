namespace RacingGame.Audio;

/// <summary>Hands single events from the game to the audio thread. Several at once count as the strongest.</summary>
internal sealed class Trigger
{
    private float strength;

    public void Pull(float newStrength)
    {
        var current = Volatile.Read(ref strength);

        while (newStrength > current)
        {
            var previous = Interlocked.CompareExchange(ref strength, newStrength, current);

            if (previous == current)
            {
                return;
            }

            current = previous;
        }
    }

    /// <returns>The strength of the event since the last call, or 0 if there was none.</returns>
    public float Take() => Interlocked.Exchange(ref strength, 0f);
}
