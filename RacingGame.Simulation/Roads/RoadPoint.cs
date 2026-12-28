namespace RacingGame.Simulation.Roads;

/// <summary>A point that the center line of a road passes through.</summary>
/// <param name="X">The position in meters.</param>
/// <param name="Y">The height in meters.</param>
/// <param name="Z">The position in meters.</param>
/// <param name="Width">The distance between the barriers in meters.</param>
/// <param name="BankDegrees">The angle across the road. Positive angles lift the left edge, as in a right turn.</param>
/// <param name="LeftBarrier">The barrier on the left up to the next point.</param>
/// <param name="RightBarrier">The barrier on the right up to the next point.</param>
/// <param name="LeftSlopeWidth">The distance in meters over which the terrain on the left blends into the road.</param>
/// <param name="RightSlopeWidth">The same distance on the right.</param>
public readonly record struct RoadPoint(
    double X,
    double Y,
    double Z,
    float Width,
    float BankDegrees,
    RoadBarrier LeftBarrier,
    RoadBarrier RightBarrier,
    float LeftSlopeWidth,
    float RightSlopeWidth)
{
    // A method, because a property would be stored in the file.
    public WorldPosition GetPosition() => new(X, Y, Z);
}
