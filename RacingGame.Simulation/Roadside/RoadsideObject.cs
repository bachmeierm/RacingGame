using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Roadside;

/// <summary>Something that stands beside a road, as it is stored. Its height follows from the ground.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="X">The position in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="YawDegrees">
/// The direction of the front, counterclockwise from +Z when seen from above. Signs face drivers with their front, the
/// arm of a lantern points there.
/// </param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
public readonly record struct RoadsideObject(RoadsideKind Kind, double X, double Z, float YawDegrees);
