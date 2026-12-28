namespace RacingGame.Simulation.Drivers;

/// <summary>How a driver should deviate from the racing line right now.</summary>
/// <param name="Offset">How far to drive to the right of the line in meters.</param>
/// <param name="MaxSpeed">The highest speed in m/s, no matter what the line allows.</param>
/// <param name="SpeedScale">The factor for the speeds of the line. More than 1 is too fast for its curves.</param>
public readonly record struct DriverOrder(float Offset, float MaxSpeed, float SpeedScale)
{
    public static DriverOrder FollowLine { get; } = new(Offset: 0f, float.PositiveInfinity, SpeedScale: 1f);
}
