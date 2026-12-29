using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Races;

/// <summary>
/// The rules of a sprint: Whoever passes all gates in their order and reaches the finish first wins. The way between
/// two gates is free.
/// </summary>
public sealed class Sprint(SprintCourse course, SprintSettings settings)
{
    public SprintPhase Phase { get; private set; }

    /// <summary>The time in seconds since the phase began.</summary>
    public float PhaseTime { get; private set; }

    /// <summary>The time until the start in seconds, rounded up.</summary>
    public int Countdown => (int)MathF.Ceiling(settings.CountdownTime - PhaseTime);

    /// <summary>The index of the gate that the player has to reach next.</summary>
    public int PlayerGate { get; private set; } = 1;

    /// <summary>The same for the opponent.</summary>
    public int OpponentGate { get; private set; } = 1;

    /// <summary>How far the player is ahead of the opponent in meters, negative if behind.</summary>
    public float Lead { get; private set; }

    /// <summary>Whether the player won. Only valid in the phase <see cref="SprintPhase.Finished"/>.</summary>
    public bool HasWon { get; private set; }

    /// <summary>Advances the race by one step.</summary>
    public void Step(WorldPosition player, WorldPosition opponent)
    {
        PhaseTime += PhysicsWorld.TimeStep;

        if (Phase == SprintPhase.Countdown && PhaseTime >= settings.CountdownTime)
        {
            Enter(SprintPhase.Racing);
        }
        else if (Phase == SprintPhase.Racing)
        {
            Race(player, opponent);
        }
    }

    /// <summary>The player gave up or was caught.</summary>
    public void Lose()
    {
        if (Phase != SprintPhase.Finished)
        {
            HasWon = false;
            Enter(SprintPhase.Finished);
        }
    }

    private void Race(WorldPosition player, WorldPosition opponent)
    {
        PlayerGate += course.Gates[PlayerGate].Contains(player) ? 1 : 0;
        OpponentGate += course.Gates[OpponentGate].Contains(opponent) ? 1 : 0;

        if (PlayerGate == course.Gates.Length || OpponentGate == course.Gates.Length)
        {
            // Nobody loses a dead heat against the computer.
            HasWon = PlayerGate == course.Gates.Length;
            Enter(SprintPhase.Finished);
            return;
        }

        Lead = course.GetRemaining(opponent, OpponentGate) - course.GetRemaining(player, PlayerGate);
    }

    private void Enter(SprintPhase phase)
    {
        Phase = phase;
        PhaseTime = 0f;
    }
}
