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

    /// <summary>What the map calls the road.</summary>
    public string RoadName { get; init; } = GameScene.CanyonName;

    /// <summary>Simple blocks in place of buildings.</summary>
    public TrackBlock[] Blocks { get; init; } = [];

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

    /// <summary>Long streets with bridges, tunnels and shortcuts, to find out what is fun to drive.</summary>
    public static Track CreatePrototype() =>
        new(
            GetFiles("prototype") with { StreetsPath = DataFolder.GetPath("prototype-streets.json") },
            new SceneObjects(),
            HasOpponent: false,
            HasCoast: true)
        {
            RoadName = "Lungomare Prova",
            Blocks = JsonFile.Load<TrackPlaces>(DataFolder.GetPath("prototype-places.json")).Blocks
        };

    private static TrackFiles GetFiles(string name) => new(
        DataFolder.GetPath($"{name}-road.json"),
        DataFolder.GetPath($"{name}-terrain.bin"),
        DataFolder.GetPath($"{name}-roadside.json"),
        DataFolder.GetPath($"{name}-nature.bin"));
}
