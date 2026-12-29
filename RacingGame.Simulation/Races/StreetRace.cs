using RacingGame.Simulation.Physics;

namespace RacingGame.Simulation.Races;

/// <summary>
/// The rules of a race in the city. All gates have to be passed in their order, the way between two gates is free. The
/// first racer is the player.
/// </summary>
public sealed class StreetRace
{
    // Without opponents, the car of the player is shown for longer.
    private const int MinIntroCars = 2;

    private readonly StreetRacePlan plan;
    private readonly StreetRaceSettings settings;
    private readonly int[] nextGates;
    private readonly float[] remaining;

    /// <param name="plan">The rules of this race.</param>
    /// <param name="course">Its gates.</param>
    /// <param name="settings">The rules of all races.</param>
    /// <param name="hasIntro">Whether the race begins with the intro instead of the countdown.</param>
    public StreetRace(StreetRacePlan plan, RaceCourse course, StreetRaceSettings settings, bool hasIntro)
    {
        this.plan = plan;
        this.settings = settings;
        Course = course;
        Phase = hasIntro ? StreetRacePhase.Intro : StreetRacePhase.Countdown;
        TimeLeft = plan.TimeLimit;
        nextGates = new int[1 + plan.Opponents.Length];
        remaining = new float[nextGates.Length];
        Array.Fill(nextGates, 1);
        Array.Fill(remaining, course.Length);
        Drift = plan.Kind == StreetRaceKind.Drift ? new DriftScore(settings) : null;
    }

    public RaceCourse Course { get; }

    public StreetRacePhase Phase { get; private set; }

    /// <summary>The time in seconds since the phase began.</summary>
    public float PhaseTime { get; private set; }

    /// <summary>Whether all cars still stand at the start.</summary>
    public bool IsWaiting => Phase is StreetRacePhase.Intro or StreetRacePhase.Countdown;

    /// <summary>The length of the intro in seconds.</summary>
    public float IntroTime => settings.IntroTimePerCar * Math.Max(RacerCount, MinIntroCars);

    /// <summary>The time until the start in seconds, rounded up. Only valid during the countdown.</summary>
    public int Countdown => (int)MathF.Ceiling(settings.CountdownTime - PhaseTime);

    public int RacerCount => nextGates.Length;

    /// <summary>The index of the gate that the player has to reach next.</summary>
    public int PlayerGate => nextGates[0];

    /// <summary>The lap of the player, beginning with 1.</summary>
    public int PlayerLap => Math.Min((PlayerGate - 1) / Course.GatesPerLap + 1, plan.Laps);

    /// <summary>The place of the player, beginning with 1.</summary>
    public int PlayerRank
    {
        get
        {
            var rank = 1;

            foreach (var distance in remaining)
            {
                rank += distance < remaining[0] ? 1 : 0;
            }

            return rank;
        }
    }

    /// <summary>The time that is left in seconds. Only valid if the race has a time limit.</summary>
    public float TimeLeft { get; private set; }

    /// <summary>The points of the player, or null if this is not a drift race.</summary>
    public DriftScore? Drift { get; }

    /// <summary>Whether the player won. Only valid in the phase <see cref="StreetRacePhase.Finished"/>.</summary>
    public bool HasWon { get; private set; }

    /// <summary>Whether the race ended because there was no time left.</summary>
    public bool IsOutOfTime { get; private set; }

    /// <param name="racer">0 for the player, then all opponents.</param>
    /// <returns>The index of the gate that the racer has to reach next.</returns>
    public int GetNextGate(int racer) => nextGates[racer];

    /// <param name="racer">0 for the player, then all opponents.</param>
    /// <returns>How far the racer is ahead of the player in meters, negative if behind.</returns>
    public float GetLead(int racer) => remaining[0] - remaining[racer];

    /// <summary>Advances the race by one step.</summary>
    /// <param name="positions">The places of all racers.</param>
    public void Step(ReadOnlySpan<WorldPosition> positions)
    {
        PhaseTime += PhysicsWorld.TimeStep;

        if (Phase == StreetRacePhase.Intro && PhaseTime >= IntroTime)
        {
            SkipIntro();
        }
        else if (Phase == StreetRacePhase.Countdown && PhaseTime >= settings.CountdownTime)
        {
            Enter(StreetRacePhase.Racing);
        }
        else if (Phase == StreetRacePhase.Racing)
        {
            Race(positions);
        }
    }

    /// <summary>Begins the countdown. Only allowed during the intro.</summary>
    public void SkipIntro() => Enter(StreetRacePhase.Countdown);

    /// <summary>The player gave up or was caught.</summary>
    public void Lose() => Finish(hasWon: false);

    private void Race(ReadOnlySpan<WorldPosition> positions)
    {
        for (var i = 0; i < nextGates.Length; i++)
        {
            if (Course.Gates[nextGates[i]].Contains(positions[i]))
            {
                nextGates[i]++;
                TimeLeft += i == 0 ? plan.GateTime : 0f;
            }
        }

        // Nobody loses a dead heat against the computer.
        if (nextGates[0] == Course.Gates.Length)
        {
            Drift?.Bank();
            Finish(Drift == null || Drift.Total >= plan.TargetScore);
            return;
        }

        if (nextGates.AsSpan().Contains(Course.Gates.Length))
        {
            Lose();
            return;
        }

        for (var i = 0; i < nextGates.Length; i++)
        {
            remaining[i] = Course.GetRemaining(positions[i], nextGates[i]);
        }

        if (plan.TimeLimit > 0f)
        {
            TimeLeft = MathF.Max(TimeLeft - PhysicsWorld.TimeStep, 0f);

            if (TimeLeft == 0f)
            {
                IsOutOfTime = true;
                Lose();
            }
        }
    }

    private void Finish(bool hasWon)
    {
        if (Phase != StreetRacePhase.Finished)
        {
            HasWon = hasWon;
            Enter(StreetRacePhase.Finished);
        }
    }

    private void Enter(StreetRacePhase phase)
    {
        Phase = phase;
        PhaseTime = 0f;
    }
}
