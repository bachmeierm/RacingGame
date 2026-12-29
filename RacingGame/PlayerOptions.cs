using RacingGame.Rendering;
using RacingGame.Tuning;

namespace RacingGame;

/// <summary>What the player has chosen in the menu. It stays after the game was closed.</summary>
internal sealed record PlayerOptions
{
    /// <summary>Lower quality is faster.</summary>
    public required GraphicsQuality Quality { get; init; }

    /// <summary>The loudness of everything from 0 to 1, in addition to the settings of the sound.</summary>
    public required float Volume { get; init; }

    public required bool IsFullscreen { get; init; }

    public static string DefaultPath => UserFolder.GetPath("options.json");

    /// <param name="path">The file, which does not need to exist yet.</param>
    /// <param name="quality">What to use before the player has chosen anything.</param>
    /// <exception cref="InvalidDataException">The file is damaged. It stays as it is.</exception>
    public static PlayerOptions Load(string path, GraphicsQuality quality)
    {
        if (!File.Exists(path))
        {
            return new PlayerOptions { Quality = quality, Volume = 1f, IsFullscreen = false };
        }

        var options = JsonFile.Load<PlayerOptions>(path);

        return options.Volume is >= 0f and <= 1f
            ? options
            : throw new InvalidDataException($"{path}: The volume must be between 0 and 1.");
    }
}
