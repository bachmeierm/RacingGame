namespace RacingGame.Simulation.Buildings;

/// <summary>How buildings fill the blocks of a style. All lengths are in meters.</summary>
/// <param name="MinWidth">The shortest front.</param>
/// <param name="MaxWidth">The longest front.</param>
/// <param name="MinDepth">The smallest distance between front and back.</param>
/// <param name="MaxDepth">The largest distance between front and back.</param>
/// <param name="MinHeight">The lowest height.</param>
/// <param name="MaxHeight">The highest height. Low buildings are more common than high ones.</param>
/// <param name="Setback">The distance to the sidewalk.</param>
/// <param name="MinGap">The smallest distance between two buildings.</param>
/// <param name="MaxGap">The largest distance between two buildings.</param>
/// <param name="PassageDistance">
/// After this length of fronts without a gap, there is a passage that a car fits through. It leads into the courtyard.
/// Null if the gaps are wide enough.
/// </param>
public sealed record BlockRules(
    float MinWidth,
    float MaxWidth,
    float MinDepth,
    float MaxDepth,
    float MinHeight,
    float MaxHeight,
    float Setback,
    float MinGap,
    float MaxGap,
    float? PassageDistance);
