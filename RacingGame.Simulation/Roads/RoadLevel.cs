namespace RacingGame.Simulation.Roads;

/// <summary>Tells roads above each other apart.</summary>
internal static class RoadLevel
{
    /// <summary>
    /// Whoever is further above or below a place than this in meters is on another road, or has left it. Trucks and a
    /// deck do not fit into less.
    /// </summary>
    public const float MaxHeightDifference = 4f;

    /// <returns>True if two cars that are close to each other can meet.</returns>
    public static bool IsSame(WorldPosition a, WorldPosition b) => Math.Abs(a.Y - b.Y) < MaxHeightDifference;
}
