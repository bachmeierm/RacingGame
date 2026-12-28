using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Drivers;

/// <summary>Lets a driver brake too late from time to time while a rival is close behind.</summary>
/// <remarks>The random numbers always start the same, so that the same drive has the same result.</remarks>
internal sealed class Mistakes
{
    // In seconds. Long enough to brake for a curve and to drive through its first half.
    private const float Duration = 3.5f;

    // How much faster than planned the driver takes the curve. High values are rare.
    private const float MinExcess = 0.08f;
    private const float MaxExcess = 0.3f;

    private uint random = 0x9E3779B9;
    private float pressureUntilNext;
    private float remainingTime;
    private float excess;

    public Mistakes()
    {
        ChooseNext();
    }

    public int Count { get; private set; }

    /// <summary>Ends a mistake, for example because the vehicle was moved.</summary>
    public void Reset()
    {
        remainingTime = 0f;
    }

    /// <param name="perMinute">The average number of mistakes in a minute under full pressure.</param>
    /// <param name="pressure">How close the rival is, from 0 to 1.</param>
    /// <param name="isBraking">Whether the driver should brake for a curve now. Mistakes only start here.</param>
    /// <returns>The factor for the planned speed in the next step.</returns>
    public float Update(float perMinute, float pressure, bool isBraking)
    {
        if (remainingTime > 0f)
        {
            remainingTime -= PhysicsWorld.TimeStep;
            return 1f + excess;
        }

        pressureUntilNext -= pressure * perMinute / 60f * PhysicsWorld.TimeStep;

        if (pressureUntilNext <= 0f && isBraking)
        {
            var size = GetRandom();
            excess = float.Lerp(MinExcess, MaxExcess, size * size);
            remainingTime = Duration;
            Count++;
            ChooseNext();
        }

        return 1f;
    }

    /// <summary>The time between random events that happen equally often on average.</summary>
    private void ChooseNext()
    {
        pressureUntilNext = -MathF.Log(1f - GetRandom());
    }

    /// <returns>A number from 0 to less than 1 (xorshift).</returns>
    private float GetRandom()
    {
        random ^= random << 13;
        random ^= random >> 17;
        random ^= random << 5;

        return (random >> 8) / (float)(1 << 24);
    }
}
