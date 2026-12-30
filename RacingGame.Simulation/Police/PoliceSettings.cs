namespace RacingGame.Simulation.Police;

/// <summary>How the police drives, and when it starts and ends a pursuit.</summary>
public sealed record PoliceSettings
{
    /// <summary>The police starts a pursuit when it sees the player drive faster than this.</summary>
    [ValueRange(50f, 250f, "km/h")]
    public required float SpeedingKmh { get; init; }

    /// <summary>Hitting another car this hard in one step counts as ramming.</summary>
    [ValueRange(0.5f, 20f, "km/h")]
    public required float RammingKmh { get; init; }

    /// <summary>The time that the player has to be chased until the heat rises by one level.</summary>
    [ValueRange(5f, 300f, "s")]
    public required float HeatTime { get; init; }

    /// <summary>How many levels the heat rises when a police car is wrecked.</summary>
    [ValueRange(0f, 3f)]
    public required float HeatPerWreck { get; init; }

    /// <summary>A crash that changes the velocity of a police car by less than this does not harm it.</summary>
    [ValueRange(1f, 60f, "km/h")]
    public required float MinDamageKmh { get; init; }

    /// <summary>A police car is a wreck when its crashes have changed its velocity by this much in total.</summary>
    [ValueRange(20f, 500f, "km/h")]
    public required float WreckKmh { get; init; }

    /// <summary>The time from one road block to the next.</summary>
    [ValueRange(5f, 300f, "s")]
    public required float RoadBlockInterval { get; init; }

    /// <summary>The mass of an SUV relative to a normal car.</summary>
    [ValueRange(1f, 3f)]
    public required float SuvMass { get; init; }

    /// <summary>The share of the grip that is left with flat tires.</summary>
    [ValueRange(0.2f, 1f)]
    public required float FlatTireGrip { get; init; }

    /// <summary>The force that slows down flat tires relative to their load.</summary>
    [ValueRange(0f, 0.5f)]
    public required float FlatTireResistance { get; init; }

    /// <summary>The most police cars that hunt at the same time.</summary>
    [ValueRange(1f, 8f)]
    public required int MaxCars { get; init; }

    /// <summary>How much faster than the player a car tries to hit them.</summary>
    [ValueRange(0f, 60f, "km/h")]
    public required float RamSpeedKmh { get; init; }

    /// <summary>The highest speed in a pursuit.</summary>
    [ValueRange(80f, 300f, "km/h")]
    public required float MaxSpeedKmh { get; init; }

    /// <summary>The power of the engine in a pursuit relative to the car of the player.</summary>
    [ValueRange(0.8f, 1.5f)]
    public required float EnginePower { get; init; }

    /// <summary>The share of the grip that the police uses in curves and for braking.</summary>
    [ValueRange(0.3f, 1f)]
    public required float GripUse { get; init; }

    /// <summary>A patrol appears at least this far away from the player, always out of sight.</summary>
    [ValueRange(60f, 400f, "m")]
    public required float MinDistance { get; init; }

    /// <summary>A patrol that is further away from the player is used again somewhere else.</summary>
    [ValueRange(150f, 1000f, "m")]
    public required float MaxDistance { get; init; }

    /// <summary>How far officers can see.</summary>
    [ValueRange(30f, 400f, "m")]
    public required float SightDistance { get; init; }

    /// <summary>How long the police still knows where the player is after it has lost sight.</summary>
    [ValueRange(0f, 10f, "s")]
    public required float MemoryTime { get; init; }

    /// <summary>The player is caught after standing next to a police car for this time.</summary>
    [ValueRange(1f, 10f, "s")]
    public required float CaughtTime { get; init; }

    /// <summary>The largest distance between the centers of both cars that counts as next to each other.</summary>
    [ValueRange(3f, 20f, "m")]
    public required float CaughtDistance { get; init; }

    /// <summary>Below this speed, the player is as good as standing.</summary>
    [ValueRange(1f, 30f, "km/h")]
    public required float CaughtSpeedKmh { get; init; }

    /// <summary>The player escapes after being far away from all police cars for this time.</summary>
    [ValueRange(1f, 60f, "s")]
    public required float EscapeTime { get; init; }

    /// <summary>The player escapes after standing unseen in a hiding place for this time, no matter how close the police is.
    /// </summary>
    [ValueRange(1f, 60f, "s")]
    public required float HiddenEscapeTime { get; init; }

    /// <summary>The distance to the nearest police car that counts as far away.</summary>
    [ValueRange(50f, 1000f, "m")]
    public required float EscapeDistance { get; init; }
}
