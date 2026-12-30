using System.Numerics;

namespace RacingGame.Simulation.Buildings;

/// <summary>
/// Closes the streets around a block with rows of buildings, also around corners and in curves. Ways into the courtyard
/// lead through arches, and walls stand where no building fits.
/// </summary>
/// <param name="plan">Receives the buildings.</param>
/// <param name="kind">What the rows consist of.</param>
/// <param name="wall">What closes the gaps between them.</param>
/// <param name="rules">The rules of the style.</param>
internal sealed class RowPlanner(LotPlan plan, BuildingKind kind, BuildingKind wall, BlockRules rules)
{
    // A direction that changes by more than 35 degrees over the front of a corner house is a corner.
    private const float MinCornerAngle = 0.6f;
    private const float MinCornerHalfWidth = 6.5f;
    private const float MaxCornerHalfWidth = 12f;

    // The half width of a corner house as a share of the shortest front.
    private const float CornerShare = 0.6f;
    private const float MinBackWidth = 1f;

    // Buildings that are smaller than this are not worth it.
    private const float MinFrontWidth = 4f;
    private const float MinBuildingDepth = 4.5f;

    // Where a street curves into the block further than this, two short fronts are better than a long one.
    private const float MaxBulge = 1f;
    private const float MaxCutShare = 0.93f;

    private const float WallLength = 3f;
    private const float WallHalfThickness = 0.2f;
    private const float WallHeight = 3f;

    // The arch above a passage.
    private const float ArchClearance = 4.8f;
    private const float MinArchHeight = 3.2f;
    private const float PortalHeight = 1.3f;
    private const float PortalHalfDepth = 0.4f;

    // How far the front of a landmark may be away from the row to be a part of it.
    private const float LandmarkReach = 0.7f;

    // Neighbors have different looks, no matter how many a kind has.
    private const int LookCount = 60;
    private const uint SeedsPerLook = 7;

    // From here to its corner, the front of a corner house follows the street.
    private readonly float cornerHalfWidth = Math.Clamp(
        rules.MinWidth * CornerShare, MinCornerHalfWidth, MaxCornerHalfWidth);

    private uint previousLook;

    // The length of fronts since the last passage. The first one comes early.
    private float passageDistance = rules.PassageDistance * 0.6f ?? 0f;

    public void CloseStreets()
    {
        if (plan.Outline.CreateInset(rules.Setback) is not { } line)
        {
            return;
        }

        var taken = FindLandmarks(line);

        // The corners first, because everybody sees them.
        foreach (var corner in FindCorners(line))
        {
            AddBuilding(line, corner - cornerHalfWidth, 2f * cornerHalfWidth);
            taken.Add((corner - cornerHalfWidth, corner + cornerHalfWidth));
        }

        if (taken.Count == 0)
        {
            FillRun(line, 0f, line.Length);
            return;
        }

        taken.Sort();

        for (var i = 0; i < taken.Count; i++)
        {
            var next = (i + 1) % taken.Count;
            FillRun(line, taken[i].End, taken[next].Start + (next == 0 ? line.Length : 0f));
        }
    }

    /// <returns>Where a landmark is already a part of the row, in distances along the line.</returns>
    private List<(float Start, float End)> FindLandmarks(ClosedLine line)
    {
        var result = new List<(float Start, float End)>();

        foreach (var lot in plan.Lots)
        {
            if (lot.Kind != BuildingKind.LandmarkPart &&
                line.TryFind(lot.GetCorner(3), LandmarkReach, out var start) &&
                line.TryFind(lot.GetCorner(2), LandmarkReach, out var end))
            {
                result.Add((start, end < start ? end + line.Length : end));
            }
        }

        return result;
    }

    /// <returns>Where the block has corners to the outside, in their order along the line.</returns>
    private List<float> FindCorners(ClosedLine line)
    {
        const float step = 1f;
        var minDistance = 2f * cornerHalfWidth + MinFrontWidth;
        var candidates = new List<(float Distance, float Sharpness)>();

        for (var distance = 0f; distance < line.Length; distance += step)
        {
            if (GetAngle(distance, cornerHalfWidth) > MinCornerAngle)
            {
                // Everywhere near a corner, the whole angle is the same. The shorter reaches find its middle.
                candidates.Add((
                    distance,
                    GetAngle(distance, cornerHalfWidth) + GetAngle(distance, cornerHalfWidth / 2f) +
                    GetAngle(distance, cornerHalfWidth / 4f)));
            }
        }

        var result = new List<float>();

        foreach (var (distance, _) in candidates.OrderByDescending(candidate => candidate.Sharpness))
        {
            if (!result.Exists(other => GetDistance(other, distance) < minDistance))
            {
                result.Add(distance);
            }
        }

        result.Sort();
        return result;

        float GetAngle(float distance, float reach) =>
            GetTurn(line.GetDirection(distance - reach), line.GetDirection(distance + reach));

        float GetDistance(float first, float second)
        {
            var distance = MathF.Abs(first - second);
            return MathF.Min(distance, line.Length - distance);
        }
    }

    /// <returns>The angle between two directions, positive if the area is on the inner side of the curve.</returns>
    private static float GetTurn(Vector2 from, Vector2 to) =>
        MathF.Atan2(-Vector2.Dot(to, ClosedLine.GetFront(from)), Vector2.Dot(from, to));

    private void FillRun(ClosedLine line, float start, float end)
    {
        while (end - start > LotPlan.Seam)
        {
            var rest = end - start;

            if (passageDistance > rules.PassageDistance && rest > LotPlan.PassageWidth && TryAddPassage(line, start))
            {
                start += LotPlan.PassageWidth;
                passageDistance = 0f;
                continue;
            }

            var width = plan.NextSingle(rules.MinWidth, rules.MaxWidth);

            if (rest - width < rules.MinWidth)
            {
                width = rest <= rules.MaxWidth ? rest : rest / 2f;
            }

            AddBuilding(line, start, width);
            passageDistance += width;
            start += width;

            var gap = MathF.Min(plan.NextSingle(rules.MinGap, rules.MaxGap), end - start);

            if (gap > LotPlan.Seam && (passageDistance <= rules.PassageDistance || gap < LotPlan.PassageWidth))
            {
                AddWalls(line, start, gap);
                start += gap;
            }
        }
    }

    /// <summary>Fills a part of the line with one building, several smaller ones or a wall.</summary>
    private void AddBuilding(ClosedLine line, float start, float width)
    {
        if (width >= MinFrontWidth && TryAddBuilding(line, start, width))
        {
            return;
        }

        if (width >= 2f * MinFrontWidth)
        {
            AddBuilding(line, start, width / 2f);
            AddBuilding(line, start + width / 2f, width / 2f);
            return;
        }

        AddWalls(line, start, width);
    }

    private bool TryAddBuilding(ClosedLine line, float start, float width)
    {
        var (from, to) = (line.GetPoint(start), line.GetPoint(start + width));
        var frontWidth = Vector2.Distance(from, to);
        var turn = GetTurn(line.GetDirection(start), line.GetDirection(start + width));

        if (frontWidth < MinFrontWidth || (frontWidth < MaxCutShare * width && turn < MinCornerAngle))
        {
            return false;
        }

        var along = (to - from) / frontWidth;
        var front = ClosedLine.GetFront(along);

        // Streets that curve into the block push the front back.
        var bulge = 0f;

        for (var distance = start; distance < start + width; distance++)
        {
            bulge = MathF.Max(bulge, -Vector2.Dot(line.GetPoint(distance) - from, front));
        }

        if (bulge > MaxBulge)
        {
            return false;
        }

        // The sides follow the neighbors, whose fronts have another direction.
        var angle = MathF.Max(
            GetTurn(line.GetDirection(start), along), GetTurn(along, line.GetDirection(start + width)));
        var slope = angle > 0f ? MathF.Tan(MathF.Min(angle, 1.2f)) : 0f;
        var maxDepth = slope > 0f ? (frontWidth - MinBackWidth) / (2f * slope) : float.PositiveInfinity;
        var height = plan.NextHeight(rules);
        var seed = NextSeed();

        foreach (var wanted in (ReadOnlySpan<float>)
                 [plan.NextSingle(rules.MinDepth, rules.MaxDepth), rules.MinDepth, rules.MinDepth * 0.6f, 0f])
        {
            var depth = MathF.Min(MathF.Max(wanted, MinBuildingDepth), maxDepth);
            var lot = new Lot(
                kind,
                (from + to) / 2f - front * (bulge + depth / 2f),
                front,
                (frontWidth - LotPlan.Seam) / 2f,
                depth / 2f,
                height,
                seed)
            {
                Taper = depth * slope
            };

            // Fronts whose direction changes a little may overlap by less than anybody can see.
            if (depth >= MinBuildingDepth * 0.6f && plan.Fits(lot, gap: 0f, margin: -0.01f))
            {
                Add(lot);
                return true;
            }
        }

        return false;
    }

    /// <summary>Keeps a way into the courtyard free and builds an arch above it.</summary>
    private bool TryAddPassage(ClosedLine line, float start)
    {
        var (from, to) = (line.GetPoint(start), line.GetPoint(start + LotPlan.PassageWidth));
        var front = ClosedLine.GetFront(Vector2.Normalize(to - from));
        var isPortal = kind == BuildingKind.Hall;
        var arch = new Lot(
            kind,
            Vector2.Zero,
            front,
            (Vector2.Distance(from, to) - LotPlan.Seam) / 2f,
            isPortal ? PortalHalfDepth : rules.MinDepth / 2f,
            isPortal
                ? ArchClearance + PortalHeight
                : MathF.Max(plan.NextHeight(rules) * 0.8f, ArchClearance + MinArchHeight),
            NextSeed())
        {
            Clearance = ArchClearance
        };
        arch = arch with { Center = (from + to) / 2f - front * arch.HalfDepth };

        // Also behind the deepest neighbors, and with room to turn if possible.
        foreach (var depth in (ReadOnlySpan<float>)[rules.MaxDepth + LotPlan.PassageWidth, rules.MaxDepth])
        {
            var passage = arch with { Center = (from + to) / 2f - front * (depth / 2f), HalfDepth = depth / 2f };

            if (plan.Fits(passage, gap: 0f, margin: -0.01f))
            {
                plan.Passages.Add(passage);
                Add(arch);
                return true;
            }
        }

        return false;
    }

    private void AddWalls(ClosedLine line, float start, float width)
    {
        var count = (int)MathF.Ceiling(width / WallLength);
        var seed = plan.NextSeed();

        for (var i = 0; i < count; i++)
        {
            var from = line.GetPoint(start + width * i / count);
            var to = line.GetPoint(start + width * (i + 1) / count);
            var front = ClosedLine.GetFront(Vector2.Normalize(to - from));

            plan.Lots.Add(new Lot(
                wall,
                (from + to) / 2f - front * WallHalfThickness,
                front,
                (Vector2.Distance(from, to) - LotPlan.Seam) / 2f,
                WallHalfThickness,
                WallHeight,
                seed));
        }
    }

    private void Add(in Lot lot)
    {
        plan.Lots.Add(lot);
        previousLook = GetLook(lot.Seed);
    }

    private static uint GetLook(uint seed) => seed / SeedsPerLook % LookCount;

    private uint NextSeed()
    {
        while (true)
        {
            var seed = plan.NextSeed();
            var look = GetLook(seed);

            if (look % 3 != previousLook % 3 && look % 4 != previousLook % 4 && look % 5 != previousLook % 5)
            {
                return seed;
            }
        }
    }
}
