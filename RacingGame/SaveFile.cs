using RacingGame.Tuning;

namespace RacingGame;

/// <summary>Keeps the progress of the player on the disk.</summary>
internal sealed class SaveFile
{
    private readonly string path;

    /// <param name="path">The file, which does not need to exist yet.</param>
    public SaveFile(string path) => this.path = path;

    /// <summary>
    /// The file of the current user. It is not in the folder of the game, because it belongs neither to the repository
    /// nor to an installation.
    /// </summary>
    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nightshift", "save.json");

    /// <returns>The progress, which is empty before the first save.</returns>
    /// <exception cref="InvalidDataException">The file is damaged. It stays as it is.</exception>
    public SaveGame Load()
    {
        if (!File.Exists(path))
        {
            return new SaveGame { Respect = 0 };
        }

        var game = JsonFile.Load<SaveGame>(path);

        return game.Respect >= 0
            ? game
            : throw new InvalidDataException($"{path}: The respect must not be negative.");
    }

    /// <summary>Allocates memory and waits for the disk.</summary>
    /// <returns>False if the disk refused, which the game survives.</returns>
    public bool TrySave(SaveGame game)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            JsonFile.Save(path, game);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"The progress was not saved: {exception.Message}");
            return false;
        }
    }
}
