using RacingGame.Simulation.Police;
using RacingGame.Simulation.Traffic;
using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>Turns what the player does in the city into respect and money.</summary>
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
    /// <param name="hideout">Where both become safe.</param>
    /// <param name="career">Receives both.</param>
    public Night(Vehicle player, RiskyDriving risk, PoliceForce police, Hideout hideout, Career career)
    {
        this.player = player;
        this.risk = risk;
        this.police = police;
        Hideout = hideout;
        Career = career;
    }

    public Hideout Hideout { get; }

    public Career Career { get; }

    /// <summary>Whether the player waits in the hideout in vain, because the police hunts them.</summary>
    public bool IsHideoutLocked { get; private set; }

    /// <summary>Must be called once in every step, after the police and the risky driving.</summary>
    /// <param name="pursuit">What has happened in the pursuit.</param>
    public void Step(PursuitEvent pursuit)
    {
        Career.Step();

        for (; nearMissCount < risk.NearMissCount; nearMissCount++)
        {
            Career.AddNearMiss();
        }

        for (; wreckCount < police.WreckCount; wreckCount++)
        {
            Career.AddWreck();
        }

        if (pursuit == PursuitEvent.Escaped)
        {
            Career.AddEscape(police.Heat.Level);
        }
        else if (pursuit == PursuitEvent.Caught)
        {
            Career.LoseTonight();
        }

        var isHunted = police.Pursuit.State != PursuitState.None;
        var isVisiting = Hideout.IsVisitedBy(player);
        IsHideoutLocked = isVisiting && isHunted;

        if (isVisiting && !isHunted)
        {
            Career.Save();
        }
    }
}
