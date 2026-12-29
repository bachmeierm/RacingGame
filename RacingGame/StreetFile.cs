using RacingGame.Simulation.Streets;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>Stores the plan of the streets in the data folder.</summary>
internal static class StreetFile
{
    /// <param name="path">The full path of the file.</param>
    /// <returns>A plan with valid streets.</returns>
    /// <exception cref="InvalidDataException">The file does not contain a valid plan.</exception>
    public static StreetPlan Load(string path)
    {
        try
        {
            var plan = JsonFile.Load<StreetPlan>(path);
            _ = new StreetNetwork(plan);

            return plan;
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"{path}: {exception.Message}", exception);
        }
    }

    public static void Save(string path, StreetPlan plan) => JsonFile.Save(path, plan);
}
