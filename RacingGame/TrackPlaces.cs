using System.Numerics;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Roadside;

namespace RacingGame;

/// <summary>What a track has besides roads and terrain, as it is stored.</summary>
/// <param name="Blocks">Simple blocks in place of buildings.</param>
/// <param name="HidingPlaces">The sheds in which the player escapes sooner. The front is open.</param>
/// <param name="Breakers">The pursuit breakers. The front is the road.</param>
internal sealed record TrackPlaces(TrackBlock[] Blocks, TrackPlace[] HidingPlaces, TrackPlace[] Breakers)
{
    public static readonly Vector3 HidingPlaceColor = new(0.13f, 0.06f, 0.035f);

    /// <param name="terrain">The ground.</param>
    public HidingPlace[] CreateHidingPlaces(HeightField terrain) =>
        [.. HidingPlaces.Select(place => new HidingPlace(place.GetPose(terrain)))];

    /// <param name="terrain">The ground.</param>
    /// <returns>All parts of all pursuit breakers.</returns>
    public StandingObject[] CreateBreakers(HeightField terrain) =>
        [.. Breakers.SelectMany(place => PursuitBreakerParts.Create(place.GetPose(terrain)))];
}
