namespace RacingGame;

/// <summary>Divides the elapsed time into steps of equal length and carries the rest over to the next frame.</summary>
/// <param name="length">The length of a step in seconds.</param>
internal sealed class FixedTimeStep(double length)
{
    private double remaining;

    /// <summary>How far the time is between the last two steps, from 0 to 1. Used to interpolate their states.</summary>
    public float InterpolationAmount => (float)(remaining / length);

    /// <param name="elapsedTime">The time since the last call. The caller limits it, which limits the steps too.</param>
    /// <returns>The number of steps to simulate now.</returns>
    public int Advance(double elapsedTime)
    {
        remaining += elapsedTime;
        var steps = (int)(remaining / length);
        remaining = Math.Max(remaining - steps * length, 0);

        return steps;
    }
}
