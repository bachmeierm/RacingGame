namespace RacingGame.Simulation.Races;

/// <summary>Everything about the cars that the rules of a duel need to know.</summary>
/// <param name="Lead">
/// The free distance in meters by which the player is ahead of the opponent, negative if the opponent is ahead and 0
/// while they are next to each other.
/// </param>
/// <param name="HasFinished">Whether one of the cars has reached the finish.</param>
/// <param name="HasPlayerFallen">Whether the player fell off the road.</param>
/// <param name="HasOpponentFallen">Whether the opponent fell off the road.</param>
public readonly record struct DuelSituation(
    float Lead,
    bool HasFinished,
    bool HasPlayerFallen,
    bool HasOpponentFallen);
