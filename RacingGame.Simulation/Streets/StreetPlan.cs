namespace RacingGame.Simulation.Streets;

/// <summary>The streets of a city. A junction where only one street ends is a dead end.</summary>
/// <param name="Junctions">Where streets meet. Each is level. The road from outside ends at the first one.</param>
/// <param name="Streets">The streets between them.</param>
/// <param name="Blocks">Which style the blocks between the streets have. The others stay empty.</param>
public sealed record StreetPlan(StreetPoint[] Junctions, StreetLine[] Streets, BlockPoint[] Blocks)
{
    /// <summary>What stands in the blocks besides the buildings that follow from their style.</summary>
    public Landmark[] Landmarks { get; init; } = [];
}
