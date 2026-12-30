namespace RacingGame.Simulation.Roadside;

public enum RoadsideKind
{
    /// <summary>A sign with an arrow to the left.</summary>
    LeftCurveSign,

    /// <summary>A sign with an arrow to the right.</summary>
    RightCurveSign,

    /// <summary>A narrow striped board.</summary>
    WarningBoard,

    Lantern,

    /// <summary>A lantern on a sidewalk.</summary>
    CityLantern,

    /// <summary>A high lamp for wide streets.</summary>
    StreetLamp,

    /// <summary>A mast with cold light.</summary>
    HarborLamp,

    /// <summary>A bin with wheels.</summary>
    TrashCan,

    NewspaperBox,
    Bench,
    Hydrant,

    /// <summary>A parking sign on a pole.</summary>
    StreetSign,

    /// <summary>A short piece of a fence. Many of them stand in a row.</summary>
    Fence,

    Barrel,

    /// <summary>A tub with flowers.</summary>
    Planter,

    /// <summary>The roof of a bus shelter with its posts.</summary>
    ShelterFrame,

    /// <summary>The back of a bus shelter with a poster.</summary>
    ShelterWall,

    /// <summary>The awning of a market stall with its posts.</summary>
    StallFrame,

    /// <summary>The goods of a market stall.</summary>
    StallTable,

    /// <summary>A light trestle with stripes. The police puts it on the road, so tracks never contain it.</summary>
    PoliceBarrier,

    /// <summary>A lamp below the ceiling of a tunnel. It follows from the road, so tracks never contain it.</summary>
    TunnelLamp,

    /// <summary>One plank of the gate before a shortcut, with a warning light. It follows from the streets.</summary>
    GatePlank,

    /// <summary>A post of a pursuit breaker. Knocking it over lets everything above fall.</summary>
    BreakerPost,

    /// <summary>The frame on the posts of a pursuit breaker.</summary>
    BreakerRack,

    /// <summary>A pipe on the rack of a pursuit breaker.</summary>
    BreakerPipe,

    /// <summary>The trunk of a small tree. It follows from the plants, so tracks never contain it.</summary>
    SmallTree,

    /// <summary>
    /// A traffic light with an arm above the lanes. It follows from the streets, so tracks never contain it.
    /// </summary>
    TrafficLight
}
