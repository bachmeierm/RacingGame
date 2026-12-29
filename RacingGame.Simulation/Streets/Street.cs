using RacingGame.Simulation.Roads;

namespace RacingGame.Simulation.Streets;

/// <summary>The part of a street between the areas of its two junctions.</summary>
/// <param name="Line">Its description in the plan.</param>
/// <param name="Road">Its curve. In the city, the shoulders are the sidewalks.</param>
/// <param name="Sections">The cross-sections that its surface consists of, closer together in curves.</param>
public sealed record Street(StreetLine Line, Road Road, StreetSection[] Sections)
{
    /// <summary>Whether the street looks like the road through the canyon.</summary>
    public bool IsCountryRoad => Line.Points is [{ Country: not null }, ..];
}
