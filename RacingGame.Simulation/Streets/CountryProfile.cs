using System.Text.Json.Serialization;
using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation.Streets;

/// <summary>What a point adds to a country road, which has shoulders and barriers instead of sidewalks.</summary>
/// <param name="BankDegrees">The angle across the road. Positive angles lift the left edge, as in a right turn.</param>
/// <param name="Left">What lies on the left of the lanes.</param>
/// <param name="Right">What lies on the right of the lanes.</param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
public readonly record struct CountryProfile(float BankDegrees, RoadSide Left, RoadSide Right)
{
    /// <summary>What carries the road up to the next point.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public RoadStructure Structure { get; init; }
}
