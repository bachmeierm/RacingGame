using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Races;

/// <summary>
/// The rules of a duel with two rounds. In the first one the player chases the opponent and wins points for being
/// close. In the second one the player leads and loses points while the opponent is close.
/// </summary>
public sealed class Duel(DuelSettings settings)
{
    /// <summary>Can be replaced at any time.</summary>
    public DuelSettings Settings { get; set; } = settings;

    public DuelPhase Phase { get; private set; }

    /// <summary>The time in seconds since the phase began.</summary>
    public float PhaseTime { get; private set; }

    /// <summary>1 or 2.</summary>
    public int Round { get; private set; } = 1;

    public float Points { get; private set; }

    /// <summary>How fast the points change, from -1 to 1. 1 is the most that is possible.</summary>
    public float PointsTrend { get; private set; }

    /// <summary>How far the chaser is behind the leader in meters, negative if the chaser is ahead.</summary>
    public float Gap { get; private set; }

    /// <summary>How long the chaser has been ahead in seconds.</summary>
    public float PassedTime { get; private set; }

    /// <summary>How long the chaser has been too far behind in seconds.</summary>
    public float LeftBehindTime { get; private set; }

    /// <summary>Whether the player won. Only valid in the phase <see cref="DuelPhase.Finished"/>.</summary>
    public bool HasWon { get; private set; }

    /// <summary>Only valid in the phase <see cref="DuelPhase.Finished"/>.</summary>
    public DuelDecision Decision { get; private set; }

    /// <summary>Whether the last round ended because a car reached the finish.</summary>
    public bool HasReachedFinish { get; private set; }

    public bool IsPlayerChasing => Round == 1;

    /// <summary>Starts the second round after the intermission.</summary>
    public void StartSecondRound()
    {
        Round = 2;
        Gap = 0f;
        HasReachedFinish = false;
        Enter(DuelPhase.Countdown);
    }

    /// <summary>Advances the duel by one step of the simulation.</summary>
    public void Step(in DuelSituation situation)
    {
        PhaseTime += PhysicsWorld.TimeStep;

        if (Phase == DuelPhase.Countdown && PhaseTime >= Settings.CountdownTime)
        {
            Enter(DuelPhase.Racing);
        }
        else if (Phase == DuelPhase.Racing)
        {
            Race(situation);
        }
    }

    private void Race(in DuelSituation situation)
    {
        Gap = IsPlayerChasing ? -situation.Lead : situation.Lead;
        PassedTime = Gap < 0f ? PassedTime + PhysicsWorld.TimeStep : 0f;
        LeftBehindTime = Gap > Settings.MaxDistance ? LeftBehindTime + PhysicsWorld.TimeStep : 0f;

        // A chaser who is ahead could not be any closer.
        var closeness = 1f - Math.Clamp(Gap / Settings.ScoringDistance, 0f, 1f);
        PointsTrend = closeness * closeness * (IsPlayerChasing ? 1f : -1f);
        Points = MathF.Max(Points + PointsTrend * Settings.PointsPerSecond * PhysicsWorld.TimeStep, 0f);

        if (situation.HasPlayerFallen || situation.HasOpponentFallen)
        {
            Finish(!situation.HasPlayerFallen, DuelDecision.Fell);
        }
        else if (PassedTime >= Settings.PassingTime)
        {
            Finish(IsPlayerChasing, DuelDecision.Passed);
        }
        else if (LeftBehindTime >= Settings.LeftBehindTime)
        {
            Finish(!IsPlayerChasing, DuelDecision.LeftBehind);
        }
        else if (!IsPlayerChasing && Points <= 0f)
        {
            Finish(hasWon: false, DuelDecision.Points);
        }
        else if (situation.HasFinished && IsPlayerChasing)
        {
            HasReachedFinish = true;
            Enter(DuelPhase.Intermission);
        }
        else if (situation.HasFinished)
        {
            HasReachedFinish = true;
            Finish(hasWon: true, DuelDecision.Points);
        }
    }

    private void Finish(bool hasWon, DuelDecision decision)
    {
        HasWon = hasWon;
        Decision = decision;
        Enter(DuelPhase.Finished);
    }

    private void Enter(DuelPhase phase)
    {
        Phase = phase;
        PhaseTime = 0f;
        PointsTrend = 0f;
        PassedTime = 0f;
        LeftBehindTime = 0f;
    }
}
