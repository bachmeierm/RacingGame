namespace RacingGame.Simulation.Crashes;

/// <summary>When the player crashes, and what that costs.</summary>
public sealed record CrashSettings
{
    /// <summary>An impact that changes the velocity of the car by this much is a crash.</summary>
    [ValueRange(15f, 200f, "km/h")]
    public required float CrashKmh { get; init; }

    /// <summary>How much more somebody withstands who drives into the side or the back of another car.</summary>
    [ValueRange(1f, 5f)]
    public required float AttackerStrength { get; init; }

    /// <summary>How long the car rolls on until the player gets it back.</summary>
    [ValueRange(0.5f, 6f, "s")]
    public required float CrashTime { get; init; }

    /// <summary>How fast the car already drives when the player gets it back.</summary>
    [ValueRange(0f, 120f, "km/h")]
    public required float RestartKmh { get; init; }

    /// <summary>After this time, the car can crash again.</summary>
    [ValueRange(0f, 10f, "s")]
    public required float ImmuneTime { get; init; }

    /// <summary>The damage of every crash. 1 is a wreck.</summary>
    [ValueRange(0f, 1f)]
    public required float Damage { get; init; }

    /// <summary>The additional damage for each 100 km/h by which the impact changes the velocity.</summary>
    [ValueRange(0f, 1f)]
    public required float DamagePer100Kmh { get; init; }
}
