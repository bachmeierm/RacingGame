using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Physics;
using RacingGame.Simulation.Races;
using RacingGame.Simulation.Streets;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>What the player has achieved: respect, money, won races and the zones that belong to them.</summary>
public sealed class Career
{
    // How long a change is worth a message, in seconds.
    private const float MessageTime = 4f;

    private readonly StreetRacePlan[] races;
    private readonly StreetRacePlan? bossRace;
    private readonly HashSet<string> wonRaces;
    private readonly bool[] ownedZones = new bool[Enum.GetValues<BlockStyle>().Length];
    private float timeSinceSaving = float.PositiveInfinity;
    private float timeSinceTakeover = float.PositiveInfinity;
    private float timeSinceUnlock = float.PositiveInfinity;
    private BlockStyle takenZone;
    private TuningPart unlockedPart;

    /// <param name="settings">What brings how much.</param>
    /// <param name="races">All races of the quarter.</param>
    /// <param name="respect">The respect from earlier nights.</param>
    /// <param name="money">The money from earlier nights.</param>
    /// <param name="wonRaces">The names of the races that the player has won.</param>
    /// <param name="hasBeatenMara">Whether the player has won against her before.</param>
    public Career(
        ProgressSettings settings,
        ReadOnlySpan<StreetRacePlan> races,
        int respect = 0,
        int money = 0,
        IEnumerable<string>? wonRaces = null,
        bool hasBeatenMara = false)
    {
        Settings = settings;
        this.races = races.ToArray();
        bossRace = Array.Find(this.races, race => race.IsBossRace);
        Respect = new Loot(respect);
        Money = new Loot(money);
        this.wonRaces = [.. wonRaces ?? []];
        HasBeatenMara = hasBeatenMara;
        UpdateZones();
    }

    public ProgressSettings Settings { get; }

    /// <summary>Makes the prizes of races higher.</summary>
    public Loot Respect { get; }

    public Loot Money { get; }

    /// <summary>The names of all races that the player has won. Nobody can take them away.</summary>
    public IReadOnlyCollection<string> WonRaces => wonRaces;

    /// <summary>Whether the whole quarter belongs to the player. That stays forever.</summary>
    public bool HasBeatenMara { get; private set; }

    public int OwnedZoneCount { get; private set; }

    /// <summary>Whether enough zones belong to the player for a race against Mara.</summary>
    public bool IsMaraUnlocked => OwnedZoneCount >= Settings.MaraUnlockZones;

    /// <summary>
    /// Whether Mara accepts a duel in the canyon, because the player has won against her in the city.
    /// </summary>
    public bool IsDuelUnlocked => HasBeatenMara || (IsMaraUnlocked && (bossRace == null || HasWon(bossRace)));

    /// <summary>The zone that the player has just taken over, or null.</summary>
    public BlockStyle? TakenZone => timeSinceTakeover < MessageTime ? takenZone : null;

    /// <summary>The part whose next stage has just become available, or null.</summary>
    public TuningPart? UnlockedPart => timeSinceUnlock < MessageTime ? unlockedPart : null;

    /// <summary>Whether the loot of the night has just been saved.</summary>
    public bool HasJustSaved => timeSinceSaving < MessageTime;

    /// <summary>Grows with every change that has to survive the end of the game.</summary>
    public int ChangeCount { get; private set; }

    /// <summary>Must be called once in every step.</summary>
    public void Step()
    {
        Respect.Step();
        Money.Step();
        timeSinceSaving += PhysicsWorld.TimeStep;
        timeSinceTakeover += PhysicsWorld.TimeStep;
        timeSinceUnlock += PhysicsWorld.TimeStep;
    }

    /// <summary>A zone belongs to whoever has won all of its races.</summary>
    public bool Owns(BlockStyle zone) => ownedZones[(int)zone];

    public bool HasWon(StreetRacePlan race) => wonRaces.Contains(race.Name);

    /// <returns>The races that are still missing until the zone belongs to the player.</returns>
    public int GetMissingRaceCount(BlockStyle zone)
    {
        var count = 0;

        foreach (var race in races)
        {
            count += race.Zone == zone && !Owns(zone) && !HasWon(race) ? 1 : 0;
        }

        return count;
    }

    /// <summary>
    /// Every race holds back one stage of its part until it is won. So the order of the victories does not matter.
    /// </summary>
    /// <returns>The highest stage of the part that the player can buy.</returns>
    public int GetUnlockedStage(TuningPart part)
    {
        var stage = TuningCatalog.StageCount;

        foreach (var race in races)
        {
            stage -= race.Unlocks == part && !HasWon(race) ? 1 : 0;
        }

        return stage;
    }

    /// <returns>A race that makes the next stage of the part available, or null if there is none.</returns>
    public StreetRacePlan? FindUnlockingRace(TuningPart part)
    {
        foreach (var race in races)
        {
            if (race.Unlocks == part && !HasWon(race))
            {
                return race;
            }
        }

        return null;
    }

    /// <returns>The money for winning the race now.</returns>
    public int GetPrize(StreetRacePlan race)
    {
        var bonus = Settings.MaxRespectBonus * MathF.Min((float)Respect.Saved / Settings.FullBonusRespect, 1f);
        var share = HasWon(race) ? Settings.RepeatedPrizeShare : 1f;

        return (int)MathF.Round(race.Prize * share * (1f + bonus) / 10f) * 10;
    }

    /// <param name="heatLevel">The level at the end of the pursuit.</param>
    public void AddEscape(int heatLevel) => AddDeed(Settings.EscapePerHeatLevel * heatLevel);

    /// <summary>The player has wrecked a police car or an opponent.</summary>
    public void AddTakedown(TakedownKind kind) =>
        AddDeed(Settings.Takedown + (kind == TakedownKind.Simple ? 0 : Settings.TakedownStyle));

    public void AddNearMiss() => AddDeed(Settings.NearMiss);

    /// <summary>The player has won a race in the city. Allocates memory for the first victory.</summary>
    public void WinRace(StreetRacePlan race)
    {
        Money.Add(GetPrize(race));
        Respect.Add(Settings.Race);

        if (!wonRaces.Add(race.Name))
        {
            return;
        }

        ChangeCount++;

        if (race is not { Zone: { } zone, Unlocks: { } part })
        {
            return;
        }

        unlockedPart = part;
        timeSinceUnlock = 0f;
        var ownedBefore = Owns(zone);
        UpdateZones();

        if (Owns(zone) && !ownedBefore)
        {
            takenZone = zone;
            timeSinceTakeover = 0f;
        }
    }

    /// <summary>The player has won the duel, which makes the quarter theirs.</summary>
    public void BeatMara()
    {
        if (!HasBeatenMara)
        {
            HasBeatenMara = true;
            ChangeCount++;
            UpdateZones();
        }
    }

    /// <summary>The police has caught the player, or their car is a wreck.</summary>
    public void LoseTonight()
    {
        Respect.Lose();
        Money.Lose();
    }

    /// <summary>Makes the loot of the night safe. Does nothing without any.</summary>
    public void Save()
    {
        if (Respect.Tonight == 0 && Money.Tonight == 0)
        {
            return;
        }

        Respect.Save();
        Money.Save();
        timeSinceSaving = 0f;
        ChangeCount++;
    }

    /// <summary>Spends saved money. Also something that costs nothing has to be stored.</summary>
    /// <returns>False if there is not enough.</returns>
    internal bool TryPay(int price)
    {
        if (price > Money.Saved)
        {
            return false;
        }

        Money.Spend(price);
        ChangeCount++;

        return true;
    }

    private void AddDeed(int respect)
    {
        Respect.Add(respect);
        Money.Add((int)MathF.Round(respect * Settings.MoneyPerRespect));
    }

    private void UpdateZones()
    {
        OwnedZoneCount = 0;

        for (var i = 0; i < ownedZones.Length; i++)
        {
            var zone = (BlockStyle)i;
            var inZone = races.Where(race => race.Zone == zone);
            ownedZones[i] = HasBeatenMara || (inZone.Any() && inZone.All(HasWon));
            OwnedZoneCount += ownedZones[i] ? 1 : 0;
        }
    }
}
