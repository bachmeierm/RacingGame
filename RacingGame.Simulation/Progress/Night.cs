using RacingGame.Simulation.Crashes;
using RacingGame.Simulation.Police;
using RacingGame.Simulation.Traffic;

namespace RacingGame.Simulation.Progress;

/// <summary>Turns what the player does in the city into respect and money.</summary>
public sealed class Night
{
    private readonly RiskyDriving risk;
    private readonly PoliceForce police;
    private int nearMissCount;
    private readonly Takedowns takedowns;
    private int takedownCount;

    /// <param name="risk">What the player risks in the traffic.</param>
    /// <param name="police">Who hunts the player.</param>
    /// <param name="takedowns">Whom the player has wrecked.</param>
    /// <param name="hideout">Where both become safe.</param>
    /// <param name="career">Receives both.</param>
    public Night(RiskyDriving risk, PoliceForce police, Takedowns takedowns, Hideout hideout, Career career)
    {
        this.risk = risk;
        this.police = police;
        this.takedowns = takedowns;
        Hideout = hideout;
        Career = career;
    }

    public Hideout Hideout { get; }

    public Career Career { get; }

    /// <summary>The car of the player is a wreck. They lose the loot of the night and wake up in the hideout.</summary>
    public void LoseCar()
    {
        Career.LoseTonight();
        Hideout.Enter();
    }

    /// <summary>Must be called once in every step, after the police and the risky driving.</summary>
    /// <param name="pursuit">What has happened in the pursuit.</param>
    /// <param name="isRacing">Whether the player drives a race.</param>
    /// <returns>True if the player has just entered the hideout.</returns>
    public bool Step(PursuitEvent pursuit, bool isRacing)
    {
        Career.Step();

        for (; nearMissCount < risk.NearMissCount; nearMissCount++)
        {
            Career.AddNearMiss();
        }

        for (; takedownCount < takedowns.Count; takedownCount++)
        {
            Career.AddTakedown(takedowns.Last.Kind);
        }

        if (pursuit == PursuitEvent.Escaped)
        {
            Career.AddEscape(police.Heat.Level);
        }
        else if (pursuit == PursuitEvent.Caught)
        {
            Career.LoseTonight();
        }

        if (!Hideout.Step(police.Pursuit.State != PursuitState.None, isRacing))
        {
            return false;
        }

        Career.Save();

        return true;
    }
}
