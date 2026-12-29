using RacingGame.Editor;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>A place to drive.</summary>
/// <param name="Files">The road, the terrain and everything on it.</param>
/// <param name="Objects">What else there is.</param>
/// <param name="HasOpponent">Whether a second car drives along the road.</param>
/// <param name="HasCoast">Whether it lies at the sea, across from the city.</param>
internal sealed record Track(TrackFiles Files, SceneObjects Objects, bool HasOpponent, bool HasCoast)
{
    /// <summary>Whether the player starts at the hideout in the city instead of on the road.</summary>
    public bool StartsInCity { get; init; }

    /// <summary>The southern canyon, where the duel takes place, and the quarter at its foot.</summary>
    public static Track CreateCanyon() =>
        new(
            GetFiles("canyon") with { StreetsPath = DataFolder.GetPath("canyon-streets.json") },
            new SceneObjects(),
            HasOpponent: true,
            HasCoast: true);

    /// <summary>A short road that leads to the test area.</summary>
    public static Track CreateTestTrack() =>
        new(GetFiles("test"), TestArea.Create(), HasOpponent: false, HasCoast: false);

    private static TrackFiles GetFiles(string name) => new(
        DataFolder.GetPath($"{name}-road.json"),
        DataFolder.GetPath($"{name}-terrain.bin"),
        DataFolder.GetPath($"{name}-roadside.json"),
        DataFolder.GetPath($"{name}-nature.bin"));
}
