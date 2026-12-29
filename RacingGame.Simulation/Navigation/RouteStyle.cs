namespace RacingGame.Simulation.Navigation;

/// <summary>How a car follows its route.</summary>
/// <param name="Lane">The lane counted from the curb, or <see cref="MiddleOfRoad"/>.</param>
/// <param name="CornerCut">
/// How far before and after a junction the car turns at most, in meters. It turns later where the corner is in the way.
/// </param>
/// <param name="LookAhead">How far ahead the route is planned in meters. Must be enough to stop.</param>
/// <param name="GripUse">The share of the grip and the brakes that the driver plans with.</param>
/// <param name="PassesBelowSpeed">
/// The driver passes cars that are slower than this in m/s, and follows the others.
/// </param>
/// <param name="MaxThrottle">The most pedal travel, from 0 to 1.</param>
public sealed record RouteStyle(
    int Lane,
    float CornerCut,
    float LookAhead,
    float GripUse,
    float PassesBelowSpeed,
    float MaxThrottle = 1f)
{
    /// <summary>The value of <see cref="Lane"/> for a driver who does not care about lanes.</summary>
    public const int MiddleOfRoad = -1;

    /// <param name="width">The width of all lanes in meters.</param>
    /// <returns>How far right of the middle the car drives in meters.</returns>
    public float GetOffset(float width)
    {
        if (Lane == MiddleOfRoad)
        {
            return 0f;
        }

        var count = RoadMap.GetLaneCount(width);
        var laneWidth = width / 2f / count;

        return width / 2f - laneWidth * (Math.Min(Lane, count - 1) + 0.5f);
    }
}
