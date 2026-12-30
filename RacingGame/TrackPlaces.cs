namespace RacingGame;

/// <summary>What a track has besides roads and terrain, as it is stored.</summary>
/// <param name="Blocks">Simple blocks in place of buildings.</param>
internal sealed record TrackPlaces(TrackBlock[] Blocks);
