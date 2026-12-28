using System.Text.Json.Serialization;

namespace RacingGame.Simulation.Roads;

/// <summary>Everything beside the lanes on one side of a road, from the inside to the outside.</summary>
/// <param name="Shoulder">The strip between the lanes and the barrier up to the next point.</param>
/// <param name="ShoulderWidth">The width of the strip in meters. 0 puts the barrier directly beside the lanes.</param>
/// <param name="Barrier">The barrier up to the next point.</param>
/// <param name="SlopeWidth">The distance in meters over which the terrain blends into the road.</param>
// Without the attribute, a struct is created empty and missing values in a file go unnoticed.
[method: JsonConstructor]
public readonly record struct RoadSide(
    RoadShoulder Shoulder,
    float ShoulderWidth,
    RoadBarrier Barrier,
    float SlopeWidth)
{
    /// <returns>The side between two control points. The widths change smoothly.</returns>
    internal static RoadSide Blend(in RoadSide start, in RoadSide end, float amount) => start with
    {
        ShoulderWidth = float.Lerp(start.ShoulderWidth, end.ShoulderWidth, amount),
        SlopeWidth = float.Lerp(start.SlopeWidth, end.SlopeWidth, amount)
    };
}
