using RacingGame.Simulation.Streets;

namespace RacingGame.Hud;

/// <summary>What the landmarks of the city are called.</summary>
internal static class LandmarkNames
{
    public static string Get(LandmarkKind kind) => kind switch
    {
        LandmarkKind.NeonTower => "STERNTURM",
        LandmarkKind.Cathedral => "KATHEDRALE",
        LandmarkKind.FerrisWheel => "RIESENRAD",
        LandmarkKind.GantryCrane => "GROSSER KRAN",
        LandmarkKind.Mansion => "VILLA PANORAMA",
        LandmarkKind.Pagoda => "JADEPAGODE",
        LandmarkKind.BellTower => "GLOCKENTURM",
        LandmarkKind.Workshop => "WERKSTATT",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "This landmark has no name.")
    };
}
