namespace RacingGame.Cars;

/// <summary>The shape of a car. All of them drive with the same body and wheels in the simulation.</summary>
internal enum CarModel
{
    Player,
    Rival,
    Traffic,
    Patrol,

    /// <summary>The heavy car of the police.</summary>
    Suv
}
