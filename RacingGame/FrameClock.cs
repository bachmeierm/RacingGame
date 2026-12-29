namespace RacingGame;

/// <summary>
/// Estimates how long a frame stays on the screen. The display shows frames evenly, but the driver lets the game
/// continue at uneven times, for example after 4 and 10 ms in turn. Movement that follows these times stutters although
/// no frame is missing.
/// </summary>
internal sealed class FrameClock
{
    // The share of a change that shows in the next frame. Smaller values are smoother, but react later when the frame
    // rate really changes.
    private const float Response = 0.05f;

    private float interval;

    // How far the returned times are behind the measured ones.
    private float delay;

    /// <param name="measuredTime">The time since the last frame in seconds.</param>
    /// <returns>The time by which the game should advance. In the long run, the sums of both are the same.</returns>
    public float Advance(float measuredTime)
    {
        interval = interval == 0f ? measuredTime : float.Lerp(interval, measuredTime, Response);
        delay += measuredTime - interval;

        var correction = MathF.Max(delay * Response, -interval);
        delay -= correction;

        return interval + correction;
    }
}
