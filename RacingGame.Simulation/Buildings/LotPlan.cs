using System.Numerics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>What stands in a block so far.</summary>
/// <param name="block">The block.</param>
/// <param name="random">Decides everything that no rule does.</param>
internal sealed class LotPlan(StreetBlock block, Random random)
{
    // Between buildings that seem to touch each other. Without it, they would share edges in the collision.
    public const float Seam = 0.02f;

    /// <summary>Wide enough for a car at a reasonable speed.</summary>
    public const float PassageWidth = 6.5f;

    // The distance between the points where a plan is checked.
    private const float CheckDistance = 2f;

    /// <summary>The line between the sidewalks and the block.</summary>
    public ClosedLine Outline { get; } = new([.. block.Outline.Select(point => new Vector2(point.X, point.Z))]);

    /// <summary>All buildings. Neighbors in a row follow each other from left to right.</summary>
    public List<Lot> Lots { get; } = [];

    /// <summary>The ways into the courtyard, which have to stay free.</summary>
    public List<Lot> Passages { get; } = [];

    /// <param name="lot">A new building.</param>
    /// <param name="gap">The least distance to other buildings.</param>
    /// <param name="margin">The least distance to the sidewalks.</param>
    public bool Fits(Lot lot, float gap, float margin) =>
        !Lots.Exists(other => other.IsCloserThan(lot, gap)) &&
        !Passages.Exists(passage => passage.IsCloserThan(lot, 0f)) &&
        IsInside(lot, margin);

    /// <returns>True if a building is completely inside of the block.</returns>
    public bool IsInside(in Lot lot, float margin)
    {
        for (var i = 0; i < 4; i++)
        {
            var (from, to) = (lot.GetCorner(i), lot.GetCorner((i + 1) % 4));
            var count = (int)MathF.Ceiling(Vector2.Distance(from, to) / CheckDistance);

            for (var j = 0; j < count; j++)
            {
                if (!Outline.Contains(Vector2.Lerp(from, to, (float)j / count)))
                {
                    return false;
                }
            }
        }

        foreach (var point in Outline.Points)
        {
            if (lot.Contains(point, margin))
            {
                return false;
            }
        }

        return true;
    }

    public float NextSingle(float minimum, float maximum) => float.Lerp(minimum, maximum, random.NextSingle());

    /// <returns>A height between both. The square makes high buildings rare.</returns>
    public float NextHeight(BlockRules rules)
    {
        var share = random.NextSingle();
        return float.Lerp(rules.MinHeight, rules.MaxHeight, share * share);
    }

    public int Next(int minimum, int limit) => random.Next(minimum, limit);

    public uint NextSeed() => (uint)random.Next();
}
