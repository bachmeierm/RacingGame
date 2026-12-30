namespace RacingGame.Simulation.Roads;

public enum RoadShape
{
    Slab,
    Guardrail,
    Rock,
    TunnelWall,
    TunnelCeiling
}

/// <summary>A closed solid shape that follows a part of a road.</summary>
/// <param name="Shape">The kind of cross-section.</param>
/// <param name="IsLeft">The side of the road, without a meaning for the slab and the ceiling.</param>
/// <param name="First">The index of the first sample.</param>
/// <param name="Last">The index of the last sample.</param>
/// <param name="FirstOverlap">How many samples the start reaches into the neighboring barrier.</param>
/// <param name="LastOverlap">How many samples the end reaches into the neighboring barrier.</param>
public readonly record struct RoadBody(
    RoadShape Shape,
    bool IsLeft,
    int First,
    int Last,
    int FirstOverlap = 0,
    int LastOverlap = 0)
{
    /// <returns>
    /// The distance to the closest end of the own part in samples. Negative inside of a neighboring barrier.
    /// </returns>
    public int GetDistanceToEnd(int index) => Math.Min(index - First - FirstOverlap, Last - LastOverlap - index);
}
