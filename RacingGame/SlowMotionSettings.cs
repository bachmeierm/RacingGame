using RacingGame.Simulation;

namespace RacingGame;

/// <summary>The values that define how time slows down when the player breaks through a guardrail.</summary>
internal sealed record SlowMotionSettings
{
    /// <summary>How fast time passes compared to normal. 1 turns the slow motion off.</summary>
    [ValueRange(0.05f, 1f)]
    public required float Speed { get; init; }

    /// <summary>How long time passes at this speed.</summary>
    [ValueRange(0f, 5f, "s")]
    public required float Duration { get; init; }

    /// <summary>How long it takes afterwards until time passes normally again.</summary>
    [ValueRange(0f, 3f, "s")]
    public required float FadeDuration { get; init; }
}
