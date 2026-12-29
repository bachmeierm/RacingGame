using RacingGame.Tuning;

namespace RacingGame;

/// <summary>
/// The files of the current user. They are not in the folder of the game, because they belong neither to the repository
/// nor to an installation.
/// </summary>
internal static class UserFolder
{
    public static string GetPath(string name) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nightshift", name);

    /// <summary>Allocates memory and waits for the disk.</summary>
    /// <returns>False if the disk refused, which the game survives.</returns>
    public static bool TrySave<T>(string path, T value)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            JsonFile.Save(path, value);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"{Path.GetFileName(path)} was not saved: {exception.Message}");
            return false;
        }
    }
}
