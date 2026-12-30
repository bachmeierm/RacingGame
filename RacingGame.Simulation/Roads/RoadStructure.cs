namespace RacingGame.Simulation.Roads;

/// <summary>What carries a road, or what lies above it.</summary>
public enum RoadStructure
{
    /// <summary>The road lies on the terrain.</summary>
    None,

    /// <summary>The road floats above the terrain, which keeps its shape.</summary>
    Bridge,

    /// <summary>Walls and a ceiling surround the road, and the terrain continues above it.</summary>
    Tunnel
}
