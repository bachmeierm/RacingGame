using System.Text.Json;
using System.Text.Json.Serialization;

namespace RacingGame.Tuning;

/// <summary>Stores a settings record as JSON in the data folder.</summary>
/// <param name="path">The full path of the file.</param>
internal sealed class SettingsFile<T>(string path)
    where T : class
{
    // Missing and misspelled names are errors, otherwise a value would silently have no effect.
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true,
        NewLine = "\n"
    };

    /// <exception cref="InvalidDataException">The file does not contain valid settings.</exception>
    public T Load()
    {
        T settings;

        try
        {
            settings = JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ??
                       throw new InvalidDataException($"{path} is empty.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{path}: {exception.Message}", exception);
        }

        foreach (var setting in Setting.GetAll(typeof(T)))
        {
            var value = setting.GetValue(settings);

            // Written so that NaN is rejected too.
            if (!(value >= setting.Range.Minimum && value <= setting.Range.Maximum))
            {
                throw new InvalidDataException(
                    $"{path}: {setting.Name} is {value}, but must be between {setting.Range.Minimum} and " +
                    $"{setting.Range.Maximum}.");
            }
        }

        return settings;
    }

    public void Save(T settings)
    {
        // Replaces the file in one step, so an error while writing does not destroy the old one.
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, Options) + "\n");
        File.Move(temporaryPath, path, overwrite: true);
    }
}
