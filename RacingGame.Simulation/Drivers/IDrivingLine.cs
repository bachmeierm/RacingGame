namespace RacingGame.Simulation.Drivers;

/// <summary>A way that a driver can follow.</summary>
public interface IDrivingLine
{
    /// <summary>At least two points in the order of driving.</summary>
    ReadOnlySpan<RacingLinePoint> Points { get; }
}
