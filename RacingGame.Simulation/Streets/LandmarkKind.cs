namespace RacingGame.Simulation.Streets;

/// <summary>Buildings that exist only once and show from far away where one is.</summary>
public enum LandmarkKind
{
    /// <summary>The highest tower of the city with bands of light.</summary>
    NeonTower,

    /// <summary>A church with two towers and a dome.</summary>
    Cathedral,

    FerrisWheel,

    /// <summary>A crane that unloads ships.</summary>
    GantryCrane,

    /// <summary>A large villa on the highest hill of the city.</summary>
    Mansion,

    /// <summary>A tower with a curved roof on every floor.</summary>
    Pagoda,

    /// <summary>The clock tower of the university.</summary>
    BellTower,

    /// <summary>The hideout of the player, which cars can enter. It belongs into a row at a street.</summary>
    Workshop
}
