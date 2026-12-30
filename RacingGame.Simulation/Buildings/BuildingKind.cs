namespace RacingGame.Simulation.Buildings;

public enum BuildingKind
{
    /// <summary>A high building with shops in the ground floor.</summary>
    Tower,

    /// <summary>A narrow house of the old town.</summary>
    TownHouse,

    /// <summary>A wide building with balconies.</summary>
    Hotel,

    /// <summary>A flat hall of the harbor.</summary>
    Hall,

    /// <summary>Shipping containers on top of each other.</summary>
    Containers,

    /// <summary>A house in a garden.</summary>
    Villa,

    /// <summary>The wall around a garden.</summary>
    GardenWall,

    /// <summary>A wall that closes a row of houses.</summary>
    YardWall,

    /// <summary>A fence of corrugated metal around a yard in the harbor.</summary>
    Fence,

    /// <summary>The mast of a crane, whose arm is only visible.</summary>
    Crane,

    /// <summary>A house with many signs in Chinatown.</summary>
    ShopHouse,

    /// <summary>A brick building of the university.</summary>
    College,

    /// <summary>The beam and the roof above the posts of a gate over a street.</summary>
    Gate,

    /// <summary>One of the two posts of a gate.</summary>
    GatePost,

    /// <summary>A rope with lanterns between two houses. It is only visible.</summary>
    Lanterns,

    // The landmarks, see LandmarkKind.
    NeonTower,
    Cathedral,
    FerrisWheel,
    GantryCrane,
    Mansion,
    Pagoda,
    BellTower,
    Workshop,

    /// <summary>A part of a landmark that is only solid. What is visible belongs to its first building.</summary>
    LandmarkPart
}
