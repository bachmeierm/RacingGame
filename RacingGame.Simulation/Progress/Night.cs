using RacingGame.Simulation.Police;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>Turns what the player does in the city into respect.</summary>
public sealed class Night
{
    private readonly Vehicle player;
    private readonly RiskyDriving risk;
    private readonly PoliceForce police;
    private int nearMissCount;
    private int wreckCount;

    /// <param name="player">The car of the player.</param>
    /// <param name="risk">What the player risks in the traffic.</param>
    /// <param name="police">Who hunts the player.</param>
    /// <param name="hideout">Where the respect becomes safe.</param>
    /// <param name="respect">Receives the respect.</param>
    public Night(Vehicle player, RiskyDriving risk, PoliceForce police, Hideout hideout, Respect respect)
    {
        this.player = player;
        this.risk = risk;
        this.police = police;
        Hideout = hideout;
        Respect = respect;
    }

    public Hideout Hideout { get; }

    public Respect Respect { get; }

    /// <summary>Whether the player waits in the hideout in vain, because the police hunts them.</summary>
    public bool IsHideoutLocked { get; private set; }

    /// <summary>Must be called once in every step, after the police and the risky driving.</summary>
    /// <param name="pursuit">What has happened in the pursuit.</param>
    public void Step(PursuitEvent pursuit)
    {
        Respect.Step();

        for (; nearMissCount < risk.NearMissCount; nearMissCount++)
        {
            Respect.AddNearMiss();
        }

        for (; wreckCount < police.WreckCount; wreckCount++)
        {
            Respect.AddWreck();
        }

        if (pursuit == PursuitEvent.Escaped)
        {
            Respect.AddEscape(police.Heat.Level);
        }
        else if (pursuit == PursuitEvent.Caught)
        {
            Respect.LoseTonight();
        }

        var isHunted = police.Pursuit.State != PursuitState.None;
        var isVisiting = Hideout.IsVisitedBy(player);
        IsHideoutLocked = isVisiting && isHunted;

        if (isVisiting && !isHunted)
        {
            Respect.Save();
        }
    }
}
