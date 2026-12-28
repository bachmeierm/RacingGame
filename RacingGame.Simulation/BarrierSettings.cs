namespace RacingGame.Simulation;

/// <summary>The values that define what breakable guardrails withstand.</summary>
public sealed record BarrierSettings
{
    /// <summary>The speed towards the guardrail at which a car breaks through.</summary>
    [ValueRange(5f, 150f, "km/h")]
    public required float GuardrailBreakSpeedKmh { get; init; }

    /// <summary>The share of its speed that a car loses with every piece that it breaks.</summary>
    [ValueRange(0f, 0.5f)]
    public required float GuardrailSpeedLoss { get; init; }
}
