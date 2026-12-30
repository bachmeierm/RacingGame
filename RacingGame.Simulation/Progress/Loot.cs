using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Progress;

/// <summary>Something that the player collects during a night. It only becomes safe in the hideout.</summary>
public sealed class Loot
{
    // How long a change is worth a message, in seconds.
    private const float MessageTime = 3f;

    private float timeSinceGain = float.PositiveInfinity;

    /// <param name="saved">The amount from earlier nights.</param>
    public Loot(int saved)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(saved);
        Saved = saved;
    }

    /// <summary>What the player has collected but not saved yet.</summary>
    public int Tonight { get; private set; }

    /// <summary>What nobody can take away any more.</summary>
    public int Saved { get; private set; }

    /// <summary>The sum of what the player got recently.</summary>
    public int LastGain { get; private set; }

    public bool HasNewGain => timeSinceGain < MessageTime;

    /// <summary>Must be called once in every step.</summary>
    internal void Step() => timeSinceGain += PhysicsWorld.TimeStep;

    internal void Add(int amount)
    {
        LastGain = HasNewGain ? LastGain + amount : amount;
        Tonight += amount;
        timeSinceGain = 0f;
    }

    internal void Lose()
    {
        Tonight = 0;
        timeSinceGain = float.PositiveInfinity;
    }

    internal void Spend(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(amount, Saved);
        Saved -= amount;
    }

    internal void Save()
    {
        Saved += Tonight;
        Tonight = 0;
    }
}
