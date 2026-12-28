namespace RacingGame.Tuning;

/// <summary>Stores a settings record as JSON in the data folder.</summary>
/// <param name="path">The full path of the file.</param>
internal sealed class SettingsFile<T>(string path)
    where T : class
{
    /// <exception cref="InvalidDataException">The file does not contain valid settings.</exception>
    public T Load()
    {
        var settings = JsonFile.Load<T>(path);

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

    public void Save(T settings) => JsonFile.Save(path, settings);
}
