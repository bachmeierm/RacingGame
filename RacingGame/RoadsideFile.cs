using RacingGame.Simulation.Roadside;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>What stands beside a road, as it is stored in the data folder.</summary>
/// <param name="Objects">The objects in any order.</param>
internal sealed record RoadsideFile(RoadsideObject[] Objects)
{
    /// <exception cref="InvalidDataException">The file does not contain roadside objects.</exception>
    public static RoadsideObject[] Load(string path) => JsonFile.Load<RoadsideFile>(path).Objects;

    public static void Save(string path, RoadsideObject[] objects) => JsonFile.Save(path, new RoadsideFile(objects));
}
