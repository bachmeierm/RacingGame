using RacingGame.Simulation.Roads;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>The control points of a road as they are stored in the data folder.</summary>
/// <param name="Points">The points from the start to the end.</param>
internal sealed record RoadFile(RoadPoint[] Points)
{
    /// <param name="path">The full path of the file.</param>
    /// <returns>The points of a valid road.</returns>
    /// <exception cref="InvalidDataException">The file does not contain a valid road.</exception>
    public static RoadPoint[] Load(string path)
    {
        try
        {
            var points = JsonFile.Load<RoadFile>(path).Points;
            _ = new Road(points);

            return points;
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"{path}: {exception.Message}", exception);
        }
    }

    public static void Save(string path, RoadPoint[] points) => JsonFile.Save(path, new RoadFile(points));
}
