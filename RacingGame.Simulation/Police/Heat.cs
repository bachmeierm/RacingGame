using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Police;

/// <summary>How seriously the police takes a pursuit. It rises with the time that the player is chased.</summary>
/// <param name="settings">How fast it rises.</param>
public sealed class Heat(PoliceSettings settings)
{
    public const int MaxLevel = 4;

    // From this level on, several cars hunt and hit the player on purpose.
    private const int TeamLevel = 2;

    private float amount;

    /// <summary>From 1 to <see cref="MaxLevel"/>.</summary>
    public int Level => Math.Min(1 + (int)amount, MaxLevel);

    /// <summary>The way to the next level from 0 to 1, always 1 at the last one.</summary>
    public float Progress => Level == MaxLevel ? 1f : amount - (int)amount;

    /// <summary>The number of cars that hunt at the same time.</summary>
    public int CarCount => Math.Min(Level < TeamLevel ? 1 : Level + 1, settings.MaxCars);

    public bool CanRam => Level >= TeamLevel;

    /// <summary>Must be called once in every step of a pursuit.</summary>
    /// <param name="state">The time only counts while the police knows where the player is.</param>
    public void Step(PursuitState state)
    {
        if (state == PursuitState.Chase)
        {
            amount = MathF.Min(amount + PhysicsWorld.TimeStep / settings.HeatTime, MaxLevel - 1);
        }
    }

    public void Reset()
    {
        amount = 0f;
    }
}
