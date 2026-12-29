using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Streets;

/// <summary>
/// Gives the block at a place its style. A place instead of the surrounding streets, so that the block keeps it when
/// these streets change.
/// </summary>
/// <param name="X">The position in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="Style">How the block looks.</param>
/// <param name="IsOpen">
/// True for a park or a square without closed rows. Only the university puts single buildings there.
/// </param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
public readonly record struct BlockPoint(double X, double Z, BlockStyle Style, bool IsOpen = false);
