namespace RacingGame.Simulation.Vehicles;

/// <summary>All parts that can be bought.</summary>
public sealed class TuningCatalog
{
    /// <summary>Every part has this many stages. Stage 0 is the stock car.</summary>
    public const int StageCount = 3;

    private readonly TuningStage[][] stages;

    /// <param name="parts">The stages of every part, the weakest first.</param>
    /// <exception cref="ArgumentException">Something is missing or makes no sense.</exception>
    public TuningCatalog(IReadOnlyDictionary<TuningPart, TuningStage[]> parts)
    {
        stages = [.. Parts.ToArray().Select(part => parts.GetValueOrDefault(part) ?? [])];

        for (var i = 0; i < stages.Length; i++)
        {
            if (stages[i].Length != StageCount || stages[i].Any(stage => stage.Price <= 0))
            {
                throw new ArgumentException($"{Parts[i]} needs {StageCount} stages with a price.", nameof(parts));
            }
        }
    }

    public static ReadOnlySpan<TuningPart> Parts => AllParts;

    private static readonly TuningPart[] AllParts = Enum.GetValues<TuningPart>();

    /// <param name="part">The part.</param>
    /// <param name="stage">From 1 to <see cref="StageCount"/>.</param>
    public TuningStage Get(TuningPart part, int stage) => stages[(int)part][stage - 1];

    /// <summary>Allocates memory.</summary>
    /// <param name="stock">The car without any parts.</param>
    /// <param name="mounted">The stages of all parts that are not stock.</param>
    public VehicleSettings Apply(VehicleSettings stock, IReadOnlyDictionary<TuningPart, int> mounted) =>
        Apply(stock, [.. AllParts.Select(part => mounted.GetValueOrDefault(part))]);

    /// <summary>Allocates memory.</summary>
    /// <param name="stock">The car without any parts.</param>
    /// <param name="mounted">The stage of each part, 0 for none.</param>
    public VehicleSettings Apply(VehicleSettings stock, ReadOnlySpan<int> mounted)
    {
        var result = stock;

        for (var i = 0; i < mounted.Length; i++)
        {
            result = mounted[i] == 0 ? result : stages[i][mounted[i] - 1].Apply(result);
        }

        return result;
    }
}
