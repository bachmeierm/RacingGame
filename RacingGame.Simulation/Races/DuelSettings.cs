namespace RacingGame.Simulation.Races;

/// <summary>The rules of a duel that can be tuned.</summary>
public sealed record DuelSettings
{
    /// <summary>The points that the chaser wins or the leader loses while the cars touch.</summary>
    [ValueRange(1f, 1000f, "/s")]
    public required float PointsPerSecond { get; init; }

    /// <summary>From this distance on, no points change. Closer cars change them faster and faster.</summary>
    [ValueRange(10f, 300f, "m")]
    public required float ScoringDistance { get; init; }

    /// <summary>A chaser who stays ahead this long wins.</summary>
    [ValueRange(1f, 60f, "s")]
    public required float PassingTime { get; init; }

    /// <summary>A chaser who is further behind than this is being left behind.</summary>
    [ValueRange(50f, 1000f, "m")]
    public required float MaxDistance { get; init; }

    /// <summary>A chaser who is being left behind for this long loses.</summary>
    [ValueRange(1f, 60f, "s")]
    public required float LeftBehindTime { get; init; }

    [ValueRange(0f, 10f, "s")]
    public required float CountdownTime { get; init; }

    /// <summary>The distance from the finish to the end of the road, where the cars can brake.</summary>
    [ValueRange(20f, 500f, "m")]
    public required float FinishBeforeEnd { get; init; }
}
