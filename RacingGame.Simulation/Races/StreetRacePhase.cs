namespace RacingGame.Simulation.Races;

public enum StreetRacePhase
{
    /// <summary>All cars wait at the start and rev their engines, while the camera shows them.</summary>
    Intro,

    /// <summary>All cars wait for the start signal.</summary>
    Countdown,
    Racing,
    Finished
}
