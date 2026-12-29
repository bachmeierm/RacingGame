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

    /// <summary>A high lamp for wide streets.</summary>
    StreetLamp,

    /// <summary>A mast with cold light.</summary>
    HarborLamp,

    /// <summary>A light trestle with stripes. The police puts it on the road, so tracks never contain it.</summary>
    PoliceBarrier
}
