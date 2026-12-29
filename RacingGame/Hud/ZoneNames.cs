using RacingGame.Simulation.Streets;

namespace RacingGame.Hud;

/// <summary>What the parts of the quarter are called.</summary>
internal static class ZoneNames
{
    public static string Get(BlockStyle style) => style switch
    {
        BlockStyle.Neon => "NEON-ALLEE",
        BlockStyle.OldTown => "ALTSTADT",
        BlockStyle.Promenade => "PROMENADE",
        BlockStyle.Harbor => "HAFEN",
        BlockStyle.Villas => "VILLENHANG",
        BlockStyle.Chinatown => "CHINATOWN",
        BlockStyle.University => "UNIVERSITÄT",
        _ => throw new ArgumentOutOfRangeException(nameof(style), style, "This zone has no name.")
    };
}
