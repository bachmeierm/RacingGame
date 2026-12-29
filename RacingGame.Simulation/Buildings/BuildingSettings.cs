using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>The rules for the blocks of every style.</summary>
/// <param name="Neon">Closed rows of towers.</param>
/// <param name="OldTown">Closed rows of narrow houses.</param>
/// <param name="Promenade">Closed rows of hotels.</param>
/// <param name="Harbor">Halls around a yard.</param>
/// <param name="Villas">Houses in gardens.</param>
/// <param name="Chinatown">Closed rows of houses with shops.</param>
/// <param name="University">Closed rows of colleges.</param>
/// <param name="Campus">Single buildings in the parks of the university.</param>
public sealed record BuildingSettings(
    BlockRules Neon,
    BlockRules OldTown,
    BlockRules Promenade,
    BlockRules Harbor,
    BlockRules Villas,
    BlockRules Chinatown,
    BlockRules University,
    BlockRules Campus)
{
    public BlockRules GetRules(BlockStyle style) => style switch
    {
        BlockStyle.Neon => Neon,
        BlockStyle.OldTown => OldTown,
        BlockStyle.Promenade => Promenade,
        BlockStyle.Harbor => Harbor,
        BlockStyle.Villas => Villas,
        BlockStyle.Chinatown => Chinatown,
        BlockStyle.University => University,
        _ => throw new ArgumentOutOfRangeException(nameof(style))
    };
}
