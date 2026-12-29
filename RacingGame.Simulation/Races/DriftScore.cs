using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Races;

/// <summary>
/// Counts the points of a drift race. Drifts in quick succession are a series, whose points only count once it is over.
/// Whoever touches something loses the points of the series.
/// </summary>
/// <param name="settings">What brings how many points.</param>
public sealed class DriftScore(StreetRaceSettings settings)
{
    private const float FullAngle = MathF.PI / 4f;
    private const float FullSpeed = 100f / 3.6f;

    // Further around, the car spins instead of drifting.
    private const float MaxAngle = MathF.PI / 2f;

    private float points;
    private float driftTime;
    private float pause;

    /// <summary>The points that nobody can take away any more.</summary>
    public float Total { get; private set; }

    /// <summary>The points of the current series, including the multiplier.</summary>
    public float Series => points * Multiplier;

    /// <summary>How many times the points of the current series count.</summary>
    public int Multiplier =>
        Math.Min(1 + (int)(driftTime / settings.DriftMultiplierTime), settings.DriftMaxMultiplier);

    /// <summary>Whether a series has points to lose.</summary>
    public bool HasSeries => points > 0f;

    /// <summary>Must be called once in every step.</summary>
    /// <param name="slideAngle">The angle between the car and its movement in radians.</param>
    /// <param name="speed">In m/s.</param>
    /// <param name="hasContact">Whether the body of the car touches something.</param>
    /// <returns>True if a touch has just ended a series.</returns>
    public bool Step(float slideAngle, float speed, bool hasContact)
    {
        if (hasContact)
        {
            var hadSeries = HasSeries;
            EndSeries();
            return hadSeries;
        }

        var angle = MathF.Abs(slideAngle);

        if (angle > float.DegreesToRadians(settings.DriftMinAngleDegrees) && angle < MaxAngle &&
            speed > settings.DriftMinSpeedKmh / 3.6f)
        {
            points += settings.DriftPoints * (angle / FullAngle) * (speed / FullSpeed) * PhysicsWorld.TimeStep;
            driftTime += PhysicsWorld.TimeStep;
            pause = 0f;
        }
        else
        {
            pause += PhysicsWorld.TimeStep;

            if (pause > settings.DriftPauseTime)
            {
                Bank();
            }
        }

        return false;
    }

    /// <summary>Ends the series and keeps its points.</summary>
    public void Bank()
    {
        Total += Series;
        EndSeries();
    }

    private void EndSeries()
    {
        points = 0f;
        driftTime = 0f;
        pause = 0f;
    }
}
