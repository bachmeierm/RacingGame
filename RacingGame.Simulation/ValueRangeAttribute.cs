namespace RacingGame.Simulation;

/// <summary>
/// The valid range of a setting. Files with other values are rejected, and the tuning window offers exactly this range.
/// </summary>
/// <param name="minimum">The smallest valid value.</param>
/// <param name="maximum">The largest valid value.</param>
/// <param name="unit">The unit to display, empty for plain numbers.</param>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ValueRangeAttribute(float minimum, float maximum, string unit = "") : Attribute
{
    public float Minimum { get; } = minimum;

    public float Maximum { get; } = maximum;

    public string Unit { get; } = unit;
}
