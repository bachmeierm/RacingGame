using RacingGame.Simulation.Vehicles;

namespace RacingGame.Simulation.Progress;

/// <summary>The parts in the car of the player and those that they can buy next.</summary>
public sealed class CarTuning
{
    private readonly TuningCatalog catalog;
    private readonly Career career;
    private readonly int[] stages = new int[TuningCatalog.Parts.Length];

    // Calculated in advance, because the menu shows them in every frame.
    private readonly CarPerformance[] nextPerformances = new CarPerformance[TuningCatalog.Parts.Length];
    private VehicleSettings stockCar;

    /// <param name="catalog">What can be bought.</param>
    /// <param name="career">Pays for it and knows the won races.</param>
    /// <param name="stockCar">The car without any parts.</param>
    /// <param name="mounted">The stages from earlier nights, or null for none.</param>
    public CarTuning(
        TuningCatalog catalog,
        Career career,
        VehicleSettings stockCar,
        IReadOnlyDictionary<TuningPart, int>? mounted = null)
    {
        this.catalog = catalog;
        this.career = career;
        this.stockCar = stockCar;

        foreach (var part in TuningCatalog.Parts)
        {
            stages[(int)part] = mounted?.GetValueOrDefault(part) ?? 0;
        }

        Update();
    }

    /// <summary>The car without any parts. Setting it allocates memory.</summary>
    public VehicleSettings StockCar
    {
        get => stockCar;
        set
        {
            stockCar = value;
            Update();
        }
    }

    /// <summary>The car with all of its parts.</summary>
    public VehicleSettings Car { get; private set; } = null!;

    public CarPerformance Performance { get; private set; }

    /// <returns>The stage in the car, 0 for the stock part.</returns>
    public int GetStage(TuningPart part) => stages[(int)part];

    /// <returns>How the car would drive with the next stage, or as now if there is none.</returns>
    public CarPerformance GetNextPerformance(TuningPart part) => nextPerformances[(int)part];

    /// <returns>The price of the next stage, 0 if there is none.</returns>
    public int GetPrice(TuningPart part) =>
        GetStage(part) == TuningCatalog.StageCount ? 0 : catalog.Get(part, GetStage(part) + 1).Price;

    /// <returns>Whether the player can buy the next stage.</returns>
    public TuningOffer GetOffer(TuningPart part)
    {
        var stage = GetStage(part);

        return stage == TuningCatalog.StageCount ? TuningOffer.Complete
            : stage >= career.GetUnlockedStage(part) ? TuningOffer.Locked
            : career.Money.Saved < GetPrice(part) ? TuningOffer.TooExpensive
            : TuningOffer.Available;
    }

    /// <summary>Pays for the next stage and mounts it. Allocates memory.</summary>
    /// <returns>False if that is not possible now.</returns>
    public bool TryBuy(TuningPart part)
    {
        if (GetOffer(part) != TuningOffer.Available)
        {
            return false;
        }

        career.Pay(GetPrice(part));
        stages[(int)part]++;
        Update();

        return true;
    }

    /// <summary>Allocates memory.</summary>
    /// <returns>The stages of all parts that are not stock.</returns>
    public Dictionary<TuningPart, int> GetMounted() =>
        TuningCatalog.Parts.ToArray().Where(part => GetStage(part) > 0).ToDictionary(part => part, GetStage);

    private void Update()
    {
        Car = catalog.Apply(stockCar, stages);
        Performance = CarPerformance.Of(Car);

        for (var i = 0; i < stages.Length; i++)
        {
            nextPerformances[i] = Performance;

            if (stages[i] < TuningCatalog.StageCount)
            {
                stages[i]++;
                nextPerformances[i] = CarPerformance.Of(catalog.Apply(stockCar, stages));
                stages[i]--;
            }
        }
    }
}
