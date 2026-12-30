using RacingGame.Simulation.Vehicles;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>Keeps the progress of the player on the disk.</summary>
internal sealed class SaveFile
{
    private readonly string path;

    /// <param name="path">The file, which does not need to exist yet.</param>
    public SaveFile(string path) => this.path = path;

    public static string DefaultPath => UserFolder.GetPath("save.json");

    /// <returns>The progress, which is empty before the first save.</returns>
    /// <exception cref="InvalidDataException">The file is damaged. It stays as it is.</exception>
    public SaveGame Load()
    {
        if (!File.Exists(path))
        {
            return new SaveGame { Respect = 0 };
        }

        var game = JsonFile.Load<SaveGame>(path);

        if (game.Respect < 0 || game.Money < 0)
        {
            throw new InvalidDataException($"{path}: Respect and money must not be negative.");
        }

        if (game.Style is { } style &&
            (style.Hue is < 0f or > 1f || style.Saturation is < 0f or > 1f || style.Brightness is < 0f or > 1f))
        {
            throw new InvalidDataException($"{path}: The paint consists of numbers from 0 to 1.");
        }

        return game.Parts.Values.All(stage => stage is >= 0 and <= TuningCatalog.StageCount)
            ? game
            : throw new InvalidDataException($"{path}: A part has at most {TuningCatalog.StageCount} stages.");
    }

    /// <summary>Allocates memory and waits for the disk.</summary>
    /// <returns>False if the disk refused, which the game survives.</returns>
    public bool TrySave(SaveGame game) => UserFolder.TrySave(path, game);
}
