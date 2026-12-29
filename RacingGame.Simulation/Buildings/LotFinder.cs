using System.Numerics;

namespace RacingGame.Simulation.Buildings;

/// <summary>Finds free places for buildings in a block.</summary>
/// <param name="plan">Receives the buildings.</param>
internal sealed class LotFinder(LotPlan plan)
{
    // How far to move on where nothing fits.
    private const float SearchStep = 1.5f;

    private const float ContainerHalfLength = 6.1f;
    private const float ContainerHalfWidth = 1.22f;
    private const float ContainerHeight = 2.6f;
    private const int MaxStackedContainers = 4;
    private const float ContainerShare = 0.6f;
    private const float ContainerClearance = 7f;

    private const float CraneHalfWidth = 1.3f;
    private const float MinCraneHeight = 30f;
    private const float MaxCraneHeight = 46f;
    private const float CraneDistance = 60f;

    private const float WallLength = 8f;
    private const float WallHalfThickness = 0.2f;
    private const float WallHeight = 1.7f;
    private const float GateHalfWidth = 5f;

    /// <summary>Places buildings around the block with gaps between them and their fronts to the streets.</summary>
    public void LineStreets(BuildingKind kind, BlockRules rules)
    {
        for (var start = 0f; start < plan.Outline.Length;)
        {
            var width = plan.NextSingle(rules.MinWidth, rules.MaxWidth);
            var depth = plan.NextSingle(rules.MinDepth, rules.MaxDepth);

            // Rather a small building than none.
            if (!TryAdd(kind, start, width, depth, rules) &&
                !TryAdd(kind, start, width = rules.MinWidth, rules.MinDepth, rules))
            {
                start += SearchStep;
                continue;
            }

            start += width + plan.NextSingle(rules.MinGap, rules.MaxGap);
        }
    }

    /// <summary>Fills the rest of the block with buildings that leave alleys between them.</summary>
    public void FillCourtyard(BuildingKind kind, BlockRules rules)
    {
        var direction = plan.Outline.GetLongestDirection();
        var across = new Vector2(direction.Y, -direction.X);
        var reach = GetReach();
        var minDistance = LotPlan.PassageWidth + MathF.Min(rules.MinWidth, rules.MinDepth) / 2f;

        for (var row = -reach; row < reach; row += SearchStep)
        {
            for (var along = -reach; along < reach; along += SearchStep)
            {
                var center = plan.Outline.Points[0] + direction * along + across * row;

                // Saves most of the work, because nearly every place is outside or already taken.
                if (!plan.Outline.Contains(center) || plan.Lots.Exists(other => other.Contains(center, minDistance)))
                {
                    continue;
                }

                var lot = new Lot(
                    kind,
                    center,
                    across,
                    plan.NextSingle(rules.MinWidth, rules.MaxWidth) / 2f,
                    plan.NextSingle(rules.MinDepth, rules.MaxDepth) / 2f,
                    plan.NextHeight(rules),
                    plan.NextSeed());

                if (plan.Fits(lot, LotPlan.PassageWidth, LotPlan.PassageWidth))
                {
                    plan.Lots.Add(lot);
                }
            }
        }
    }

    /// <summary>Puts cranes on free places behind the halls.</summary>
    public void AddCranes()
    {
        const int tryCount = 40;
        const int maxCount = 2;

        var (minimum, maximum) = GetBounds();
        var count = 0;

        for (var i = 0; i < tryCount && count < maxCount; i++)
        {
            var angle = plan.NextSingle(0f, 1f) * MathF.Tau;
            var lot = new Lot(
                BuildingKind.Crane,
                new Vector2(plan.NextSingle(minimum.X, maximum.X), plan.NextSingle(minimum.Y, maximum.Y)),
                new Vector2(MathF.Cos(angle), MathF.Sin(angle)),
                CraneHalfWidth,
                CraneHalfWidth,
                plan.NextSingle(MinCraneHeight, MaxCraneHeight),
                plan.NextSeed());

            if (plan.IsInside(lot, ContainerClearance) && !plan.Lots.Exists(other => other.IsCloserThan(lot,
                    other.Kind == BuildingKind.Crane ? CraneDistance : ContainerClearance)))
            {
                plan.Lots.Add(lot);
                count++;
            }
        }
    }

    /// <summary>Fills the rest of the block with stacks of containers that leave lanes between them.</summary>
    public void StackContainers()
    {
        const float alongDistance = 2f * ContainerHalfLength + 9f;
        const float acrossDistance = 2f * ContainerHalfWidth + 0.4f;
        const int stacksPerRow = 3;
        const float rowDistance = stacksPerRow * acrossDistance + 9f;

        var direction = plan.Outline.GetLongestDirection();
        var across = new Vector2(direction.Y, -direction.X);
        var reach = GetReach();

        for (var along = -reach; along < reach; along += alongDistance)
        {
            for (var row = -reach; row < reach; row += rowDistance)
            {
                for (var i = 0; i < stacksPerRow; i++)
                {
                    if (plan.NextSingle(0f, 1f) > ContainerShare)
                    {
                        continue;
                    }

                    var lot = new Lot(
                        BuildingKind.Containers,
                        plan.Outline.Points[0] + direction * along + across * (row + i * acrossDistance),
                        across,
                        ContainerHalfLength,
                        ContainerHalfWidth,
                        ContainerHeight * plan.Next(1, MaxStackedContainers + 1),
                        plan.NextSeed());

                    if (plan.IsInside(lot, ContainerClearance) && !plan.Lots.Exists(other =>
                            other.Kind != BuildingKind.Containers && other.IsCloserThan(lot, ContainerClearance)))
                    {
                        plan.Lots.Add(lot);
                    }
                }
            }
        }
    }

    /// <summary>Puts walls between the gardens and the sidewalk, with a gate in front of every building.</summary>
    public void AddGardenWalls()
    {
        var gates = plan.Lots.Select(lot => lot.Center + lot.Front * lot.HalfDepth).ToArray();
        var fronts = plan.Lots.Select(lot => lot.Front).ToArray();
        var count = (int)(plan.Outline.Length / WallLength);

        for (var i = 0; i < count; i++)
        {
            var from = plan.Outline.GetPoint(plan.Outline.Length * i / count);
            var to = plan.Outline.GetPoint(plan.Outline.Length * (i + 1) / count);
            var along = Vector2.Normalize(to - from);
            var front = ClosedLine.GetFront(along);
            var middle = (from + to) / 2f - front * (WallHalfThickness + 0.1f);
            var isGate = false;

            for (var j = 0; j < gates.Length; j++)
            {
                var offset = middle - gates[j];
                isGate |= Vector2.Dot(offset, fronts[j]) > 0f && offset.Length() < 2f * WallLength + 4f &&
                          MathF.Abs(Vector2.Dot(offset, new Vector2(fronts[j].Y, -fronts[j].X))) < GateHalfWidth;
            }

            if (!isGate)
            {
                plan.Lots.Add(new Lot(
                    BuildingKind.GardenWall,
                    middle,
                    front,
                    Vector2.Distance(from, to) / 2f - LotPlan.Seam,
                    WallHalfThickness,
                    WallHeight,
                    plan.NextSeed()));
            }
        }
    }

    private bool TryAdd(BuildingKind kind, float start, float width, float depth, BlockRules rules)
    {
        var (from, to) = (plan.Outline.GetPoint(start), plan.Outline.GetPoint(start + width));

        // Around a corner, the front would be much shorter than its part of the outline.
        if (Vector2.Distance(from, to) < 0.97f * width)
        {
            return false;
        }

        // The block is on the left of its outline.
        var along = Vector2.Normalize(to - from);
        var front = ClosedLine.GetFront(along);
        var distance = rules.Setback;

        // Streets that curve into the block push the front back.
        for (var place = start; place < start + width; place++)
        {
            distance = MathF.Max(distance, rules.Setback - Vector2.Dot(plan.Outline.GetPoint(place) - from, front));
        }

        var lot = new Lot(
            kind,
            (from + to) / 2f - front * (distance + depth / 2f),
            front,
            Vector2.Distance(from, to) / 2f,
            depth / 2f,
            plan.NextHeight(rules),
            plan.NextSeed());

        // The setback of the front was already considered, so a little less has to be enough.
        if (!plan.Fits(lot, rules.MinGap, 0.9f * MathF.Min(rules.Setback, rules.MinGap)))
        {
            return false;
        }

        plan.Lots.Add(lot);
        return true;
    }

    /// <returns>The distance from the first point of the outline to the furthest one.</returns>
    private float GetReach()
    {
        var result = 0f;

        foreach (var point in plan.Outline.Points)
        {
            result = MathF.Max(result, Vector2.Distance(point, plan.Outline.Points[0]));
        }

        return result;
    }

    private (Vector2 Minimum, Vector2 Maximum) GetBounds()
    {
        var (minimum, maximum) = (plan.Outline.Points[0], plan.Outline.Points[0]);

        foreach (var point in plan.Outline.Points)
        {
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }

        return (minimum, maximum);
    }
}
