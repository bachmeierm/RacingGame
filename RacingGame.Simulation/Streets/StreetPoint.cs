using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Streets;

/// <summary>A junction, or a point that a street passes through.</summary>
/// <param name="X">The position in meters.</param>
/// <param name="Y">The height in meters.</param>
/// <param name="Z">The position in meters.</param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
public readonly record struct StreetPoint(double X, double Y, double Z)
{
    // A method, because a property would be stored in the file.
    public WorldPosition GetPosition() => new(X, Y, Z);
}
