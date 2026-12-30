namespace RacingGame.Simulation.Crashes;

/// <summary>What the cars withstand that the player can wreck.</summary>
public sealed record RivalSettings
{
    /// <summary>A crash that changes the velocity of a car by less than this does not harm it.</summary>
    [ValueRange(1f, 60f, "km/h")]
    public required float MinDamageKmh { get; init; }

    /// <summary>A car is a wreck when its crashes have changed its velocity by this much in total.</summary>
    [ValueRange(20f, 500f, "km/h")]
    public required float WreckKmh { get; init; }

    /// <summary>A single impact that changes the velocity this much is enough, too.</summary>
    [ValueRange(10f, 200f, "km/h")]
    public required float TakedownKmh { get; init; }

    /// <summary>How long an opponent in a race stands still after a takedown.</summary>
    [ValueRange(0f, 20f, "s")]
    public required float RaceWreckTime { get; init; }
}
