namespace RacingGame;

/// <summary>Slows down the time of the game for a moment.</summary>
/// <remarks>The simulation keeps its fixed step and only advances less often, so its results stay the same.</remarks>
internal sealed class SlowMotion(SlowMotionSettings settings)
{
    private SlowMotionSettings current = settings;
    private float elapsed;

    /// <summary>Can be replaced at any time.</summary>
    public SlowMotionSettings Settings { get; set; } = settings;

    /// <summary>Whether time is slowed down.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Has no effect while time is already slowed down, so that several impacts count as one.</summary>
    public void Start()
    {
        if (!IsActive)
        {
            Start(Settings);
        }
    }

    /// <summary>Slows time down in another way, also if it is already slowed down.</summary>
    public void Start(SlowMotionSettings other)
    {
        current = other;
        IsActive = true;
        elapsed = 0f;
    }

    public void Stop()
    {
        IsActive = false;
    }

    /// <param name="deltaTime">The real time since the last call in seconds.</param>
    /// <returns>The time that passes in the game.</returns>
    public float Advance(float deltaTime)
    {
        if (!IsActive)
        {
            return deltaTime;
        }

        elapsed += deltaTime;

        if (elapsed >= current.Duration + current.FadeDuration)
        {
            IsActive = false;
            return deltaTime;
        }

        if (elapsed <= current.Duration)
        {
            return deltaTime * current.Speed;
        }

        var share = (elapsed - current.Duration) / current.FadeDuration;
        var smoothShare = share * share * (3f - 2f * share);

        return deltaTime * float.Lerp(current.Speed, 1f, smoothShare);
    }
}
