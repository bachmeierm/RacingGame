using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Roads;

/// <summary>A point that the center line of a road passes through.</summary>
/// <param name="X">The position in meters.</param>
/// <param name="Y">The height in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="Width">The width of all lanes in meters, without the shoulders.</param>
/// <param name="BankDegrees">The angle across the road. Positive angles lift the left edge, as in a right turn.</param>
/// <param name="Left">What lies on the left of the lanes.</param>
/// <param name="Right">What lies on the right of the lanes.</param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
public readonly record struct RoadPoint(
    double X,
    double Y,
    double Z,
    float Width,
    float BankDegrees,
    RoadSide Left,
    RoadSide Right)
{
    /// <summary>What carries the road up to the next point.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public RoadStructure Structure { get; init; }

    // A method, because a property would be stored in the file.
    public WorldPosition GetPosition() => new(X, Y, Z);
}
