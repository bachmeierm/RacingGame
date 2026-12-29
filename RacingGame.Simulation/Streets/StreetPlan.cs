namespace RacingGame.Simulation.Streets;

/// <summary>The streets of a city. A junction where only one street ends is a dead end.</summary>
/// <param name="Junctions">Where streets meet. Each of them is level.</param>
/// <param name="Streets">The streets between them.</param>
public sealed record StreetPlan(StreetPoint[] Junctions, StreetLine[] Streets);
