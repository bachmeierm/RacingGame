using RacingGame.Editor;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>A place to drive.</summary>
/// <param name="Files">The road and the terrain.</param>
/// <param name="Objects">What else there is.</param>
/// <param name="HasOpponent">Whether a second car drives along the road.</param>
internal sealed record Track(TrackFiles Files, SceneObjects Objects, bool HasOpponent)
{
    /// <summary>The southern canyon, where the duel takes place.</summary>
    public static Track CreateCanyon() => new(GetFiles("canyon"), new SceneObjects(), HasOpponent: true);

    /// <summary>A short road that leads to the test area.</summary>
    public static Track CreateTestTrack() => new(GetFiles("test"), TestArea.Create(), HasOpponent: false);

    private static TrackFiles GetFiles(string name) =>
        new(DataFolder.GetPath($"{name}-road.json"), DataFolder.GetPath($"{name}-terrain.bin"));
}
