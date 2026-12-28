using RacingGame.Editor;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>A place to drive.</summary>
/// <param name="Files">The road and the terrain.</param>
/// <param name="Objects">What else there is.</param>
internal sealed record Track(TrackFiles Files, SceneObjects Objects)
{
    /// <summary>The southern canyon, where the duel takes place.</summary>
    public static Track CreateCanyon() => new(GetFiles("canyon"), new SceneObjects());

    /// <summary>A short road that leads to the test area.</summary>
    public static Track CreateTestTrack() => new(GetFiles("test"), TestArea.Create());

    private static TrackFiles GetFiles(string name) =>
        new(DataFolder.GetPath($"{name}-road.json"), DataFolder.GetPath($"{name}-terrain.bin"));
}
