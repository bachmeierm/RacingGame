using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Progress;

/// <summary>
/// The rules of respect: The player collects it during the night, loses it when the police catches them, and keeps it
/// forever once it is saved.
/// </summary>
public sealed class Respect
{
    // How long a change is worth a message, in seconds.
    private const float MessageTime = 3f;

    private float timeSinceGain = float.PositiveInfinity;
    private float timeSinceSaving = float.PositiveInfinity;

    /// <param name="settings">What brings how much.</param>
    /// <param name="saved">The respect from earlier nights.</param>
    /// <param name="hasBeatenMara">Whether the player has won against her before.</param>
    public Respect(RespectSettings settings, int saved, bool hasBeatenMara = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(saved);
        Settings = settings;
        Saved = saved;
        HasBeatenMara = hasBeatenMara;
    }

    public RespectSettings Settings { get; }

    /// <summary>What the player has collected but not saved yet.</summary>
    public int Tonight { get; private set; }

    /// <summary>What nobody can take away any more.</summary>
    public int Saved { get; private set; }

    /// <summary>Whether enough respect is safe for a duel against Mara.</summary>
    public bool IsMaraUnlocked => Saved >= Settings.MaraUnlock;

    /// <summary>Whether the quarter belongs to the player. That stays forever.</summary>
    public bool HasBeatenMara { get; private set; }

    /// <summary>The sum of what the player got recently.</summary>
    public int LastGain { get; private set; }

    public bool HasNewGain => timeSinceGain < MessageTime;

    /// <summary>Whether the respect of the night has just been saved.</summary>
    public bool HasJustSaved => timeSinceSaving < MessageTime;

    /// <summary>Must be called once in every step.</summary>
    public void Step()
    {
        timeSinceGain += PhysicsWorld.TimeStep;
        timeSinceSaving += PhysicsWorld.TimeStep;
    }

    /// <param name="heatLevel">The level at the end of the pursuit.</param>
    public void AddEscape(int heatLevel) => Add(Settings.EscapePerHeatLevel * heatLevel);

    public void AddWreck() => Add(Settings.Wreck);

    public void AddNearMiss() => Add(Settings.NearMiss);

    /// <summary>For a won race in the city.</summary>
    public void AddRace() => Add(Settings.Race);

    /// <summary>The player has won the duel, which makes the quarter theirs.</summary>
    public void BeatMara() => HasBeatenMara = true;

    /// <summary>The police has caught the player.</summary>
    public void LoseTonight()
    {
        Tonight = 0;
        timeSinceGain = float.PositiveInfinity;
    }

    /// <summary>Makes the respect of the night safe. Does nothing without any.</summary>
    public void Save()
    {
        if (Tonight == 0)
        {
            return;
        }

        Saved += Tonight;
        Tonight = 0;
        timeSinceSaving = 0f;
    }

    private void Add(int amount)
    {
        LastGain = HasNewGain ? LastGain + amount : amount;
        Tonight += amount;
        timeSinceGain = 0f;
    }
}
