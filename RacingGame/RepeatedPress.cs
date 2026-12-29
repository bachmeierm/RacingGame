namespace RacingGame;

/// <summary>Turns a held direction into steps: one at once, and more after a while.</summary>
internal struct RepeatedPress
{
    // In seconds.
    private const float FirstDelay = 0.35f;
    private const float NextDelay = 0.11f;

    private int heldDirection;
    private float waitingTime;

    /// <param name="direction">-1, 0 or 1.</param>
    /// <param name="deltaTime">The time since the last update in seconds.</param>
    /// <returns>The step to make now: -1, 0 or 1.</returns>
    public int Update(int direction, float deltaTime)
    {
        if (direction != heldDirection)
        {
            heldDirection = direction;
            waitingTime = FirstDelay;
            return direction;
        }

        waitingTime -= deltaTime;

        if (direction == 0 || waitingTime > 0f)
        {
            return 0;
        }

        waitingTime = NextDelay;
        return direction;
    }
}
