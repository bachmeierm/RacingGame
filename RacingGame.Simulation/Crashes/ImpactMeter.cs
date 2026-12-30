using System.Numerics;
using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Crashes;

/// <summary>
/// Measures how hard a car hits something. An impact takes several steps, whose parts add up as long as they follow
/// each other closely. Scraping along a wall never adds up to much.
/// </summary>
internal struct ImpactMeter
{
    // Parts of an impact follow each other within about this time in seconds.
    private const float ImpactTime = 0.08f;

    private Vector3 previousVelocity;
    private Vector3 change;

    /// <summary>How much the current impact has changed the velocity in m/s.</summary>
    public readonly float Strength => change.Length();

    /// <summary>The velocity before the last step.</summary>
    public readonly Vector3 PreviousVelocity => previousVelocity;

    /// <summary>Forgets everything. Must be called when the car was put somewhere else.</summary>
    public void Reset(Vector3 velocity)
    {
        previousVelocity = velocity;
        change = Vector3.Zero;
    }

    /// <summary>Must be called after every step of the world.</summary>
    /// <param name="velocity">The velocity of the car.</param>
    /// <param name="hasContact">Whether its body touches something.</param>
    /// <param name="verticalShare">How much of a vertical impact counts, from 0 to 1.</param>
    /// <returns>How much this step alone has changed the velocity in m/s, or 0 without a contact.</returns>
    public float Step(Vector3 velocity, bool hasContact, float verticalShare)
    {
        var step = hasContact ? velocity - previousVelocity : Vector3.Zero;
        change = change * (1f - PhysicsWorld.TimeStep / ImpactTime) + step * new Vector3(1f, verticalShare, 1f);
        previousVelocity = velocity;

        return step.Length();
    }
}
