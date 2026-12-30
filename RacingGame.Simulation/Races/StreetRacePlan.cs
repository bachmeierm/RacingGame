using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Races;

/// <summary>A race that is offered in the city.</summary>
public sealed record StreetRacePlan
{
    public required string Name { get; init; }

    public required StreetRaceKind Kind { get; init; }

    /// <summary>The part of the quarter that it belongs to, or null for the race against Mara.</summary>
    public BlockStyle? Zone { get; init; }

    /// <summary>The money for the first victory.</summary>
    public required int Prize { get; init; }

    /// <summary>The start, all gates and the finish. A circuit ends at its start, which is not repeated.</summary>
    public required RacePoint[] Points { get; init; }

    /// <summary>The number of laps, only for circuits.</summary>
    public int Laps { get; init; } = 1;

    /// <summary>How good each opponent is, from 1 to 3. Empty for races against the clock.</summary>
    public int[] Opponents { get; init; } = [];

    /// <summary>The time at the start in seconds, or 0 if it does not matter.</summary>
    public float TimeLimit { get; init; }

    /// <summary>The additional time for every gate in seconds.</summary>
    public float GateTime { get; init; }

    /// <summary>The points that a drift needs.</summary>
    public int TargetScore { get; init; }

    /// <summary>
    /// The first victory makes the next stage of this part available. Null for the race against Mara, which opens the
    /// way to the duel instead.
    /// </summary>
    public TuningPart? Unlocks { get; init; }

    /// <summary>Whether the only opponent is Mara.</summary>
    public bool IsBossRace => Zone == null;

    /// <summary>Whether the player races alone against the clock.</summary>
    public bool IsAlone => Kind is StreetRaceKind.Checkpoint or StreetRaceKind.Drift;

    /// <exception cref="ArgumentException">The values do not fit the kind of the race.</exception>
    public void Validate()
    {
        var isValid = IsAlone
            ? Opponents.Length == 0 && TimeLimit > 0f && Laps == 1
            : Opponents.Length is > 0 and <= StreetRaces.MaxOpponentCount && TimeLimit == 0f &&
              Opponents.All(level => level is >= 1 and <= StreetRaceSettings.MaxLevel);
        isValid &= Kind == StreetRaceKind.Circuit ? Laps > 1 && Points.Length > 2 : Laps == 1;
        isValid &= Kind == StreetRaceKind.Drift == TargetScore > 0;
        isValid &= Prize > 0;
        isValid &= IsBossRace ? Unlocks == null && Opponents.Length == 1 : Unlocks != null;

        if (!isValid)
        {
            throw new ArgumentException($"The rules of the race {Name} do not fit its kind.");
        }
    }
}
