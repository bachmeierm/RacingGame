using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>The rules for the blocks of every style.</summary>
public sealed record BuildingSettings(
    BlockRules Neon,
    BlockRules OldTown,
    BlockRules Promenade,
    BlockRules Harbor,
    BlockRules Villas)
{
    public BlockRules GetRules(BlockStyle style) => style switch
    {
        BlockStyle.Neon => Neon,
        BlockStyle.OldTown => OldTown,
        BlockStyle.Promenade => Promenade,
        BlockStyle.Harbor => Harbor,
        BlockStyle.Villas => Villas,
        _ => throw new ArgumentOutOfRangeException(nameof(style))
    };
}
