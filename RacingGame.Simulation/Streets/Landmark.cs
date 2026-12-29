using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Streets;

/// <summary>A landmark in the plan of a city. It has to stand inside of a block.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="X">The position in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="YawDegrees">The direction of its front. 0 is +Z, 90 is +X.</param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
public readonly record struct Landmark(LandmarkKind Kind, double X, double Z, float YawDegrees);
