using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Police;

/// <summary>
/// How seriously the police takes a pursuit. It rises with the time that the player is chased, and with every wreck.
/// </summary>
/// <param name="settings">How fast it rises.</param>
public sealed class Heat(PoliceSettings settings)
{
    public const int MaxLevel = 4;

    // From this level on, several cars hunt and hit the player on purpose.
    private const int TeamLevel = 2;
    private const int RoadBlockLevel = 3;
    private const int SpecialForcesLevel = 4;

    private float amount;

    /// <summary>From 1 to <see cref="MaxLevel"/>.</summary>
    public int Level => Math.Min(1 + (int)amount, MaxLevel);

    /// <summary>The way to the next level from 0 to 1, always 1 at the last one.</summary>
    public float Progress => Level == MaxLevel ? 1f : amount - (int)amount;

    /// <summary>The number of cars that hunt at the same time.</summary>
    public int CarCount => Math.Min(Level < TeamLevel ? 1 : Level + 1, settings.MaxCars);

    public bool CanRam => Level >= TeamLevel;

    public bool HasRoadBlocks => Level >= RoadBlockLevel;

    public bool HasSpikes => Level >= SpecialForcesLevel;

    public bool HasSuvs => Level >= SpecialForcesLevel;

    /// <summary>Whether a car drives in front of the player and slows them down.</summary>
    public bool CanBox => Level >= SpecialForcesLevel;

    /// <summary>Must be called once in every step of a pursuit.</summary>
    /// <param name="state">The time only counts while the police knows where the player is.</param>
    public void Step(PursuitState state)
    {
        if (state == PursuitState.Chase)
        {
            Raise(PhysicsWorld.TimeStep / settings.HeatTime);
        }
    }

    /// <summary>Must be called when a police car is wrecked in a pursuit.</summary>
    public void AddWreck() => Raise(settings.HeatPerWreck);

    public void Reset()
    {
        amount = 0f;
    }

    private void Raise(float levels)
    {
        amount = MathF.Min(amount + levels, MaxLevel - 1);
    }
}
