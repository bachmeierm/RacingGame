using System.Numerics;
using RacingGame.Simulation.Streets;

namespace RacingGame.Simulation.Buildings;

/// <summary>Finds free places for buildings in a block.</summary>
internal sealed class LotFinder
{
    // Between buildings that seem to touch each other. Without it, they would share edges in the collision.
    private const float Seam = 0.02f;

    // Wide enough for a car at a reasonable speed.
    private const float PassageWidth = 6.5f;

    // How far to move on where nothing fits, and the distance between the points where a plan is checked.
    private const float SearchStep = 1.5f;
    private const float CheckDistance = 2f;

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

    private readonly Random random;
    private readonly Vector2[] outline;
    private readonly float[] distances;
    private readonly float length;
    private readonly List<Lot> lots = [];
    private readonly List<Lot> passages = [];

    public LotFinder(StreetBlock block, Random random)
    {
        this.random = random;
        outline = [.. block.Outline.Select(point => new Vector2(point.X, point.Z))];
        distances = new float[outline.Length + 1];

        for (var i = 0; i < outline.Length; i++)
        {
            distances[i + 1] = distances[i] + Vector2.Distance(outline[i], outline[(i + 1) % outline.Length]);
        }

        length = distances[^1];
    }

    public IReadOnlyList<Lot> Lots => lots;

    /// <summary>Places buildings side by side around the block, with their fronts to the streets.</summary>
    public void LineStreets(BuildingKind kind, BlockRules rules)
    {
        var passageDistance = 0f;

        for (var start = 0f; start < length;)
        {
            var width = NextSingle(rules.MinWidth, rules.MaxWidth);
            var depth = NextSingle(rules.MinDepth, rules.MaxDepth);

            // Rather a small building than none.
            if (!TryAdd(kind, start, width, depth, rules) &&
                !TryAdd(kind, start, width = rules.MinWidth, rules.MinDepth, rules))
            {
                start += SearchStep;
                continue;
            }

            passageDistance += width;
            start += width + Seam;

            if (passageDistance > rules.PassageDistance &&
                (TryAddPassage(start, rules.MaxDepth + PassageWidth) || TryAddPassage(start, rules.MaxDepth)))
            {
                start += PassageWidth;
                passageDistance = 0f;
            }
            else
            {
                start += NextSingle(rules.MinGap, rules.MaxGap);
            }
        }
    }

    /// <summary>Fills the rest of the block with buildings that leave alleys between them.</summary>
    public void FillCourtyard(BuildingKind kind, BlockRules rules)
    {
        var direction = GetLongestDirection();
        var across = new Vector2(direction.Y, -direction.X);
        var reach = outline.Max(point => Vector2.Distance(point, outline[0]));
        var minDistance = PassageWidth + MathF.Min(rules.MinWidth, rules.MinDepth) / 2f;

        for (var row = -reach; row < reach; row += SearchStep)
        {
            for (var along = -reach; along < reach; along += SearchStep)
            {
                var center = outline[0] + direction * along + across * row;

                // Saves most of the work, because nearly every place is outside or already taken.
                if (!Contains(center) || lots.Exists(other => other.Contains(center, minDistance)))
                {
                    continue;
                }

                var share = random.NextSingle();
                var lot = new Lot(
                    kind,
                    center,
                    across,
                    NextSingle(rules.MinWidth, rules.MaxWidth) / 2f,
                    NextSingle(rules.MinDepth, rules.MaxDepth) / 2f,
                    float.Lerp(rules.MinHeight, rules.MaxHeight, share * share),
                    NextSeed());

                if (!lots.Exists(other => other.IsCloserThan(lot, PassageWidth)) &&
                    !passages.Exists(passage => passage.IsCloserThan(lot, 0f)) &&
                    IsInside(lot, PassageWidth))
                {
                    lots.Add(lot);
                }
            }
        }
    }

    /// <summary>Puts cranes on free places behind the halls.</summary>
    public void AddCranes()
    {
        const int tryCount = 40;
        const int maxCount = 2;

        var (minimum, maximum) = (outline.Aggregate(Vector2.Min), outline.Aggregate(Vector2.Max));
        var count = 0;

        for (var i = 0; i < tryCount && count < maxCount; i++)
        {
            var angle = random.NextSingle() * MathF.Tau;
            var lot = new Lot(
                BuildingKind.Crane,
                new Vector2(NextSingle(minimum.X, maximum.X), NextSingle(minimum.Y, maximum.Y)),
                new Vector2(MathF.Cos(angle), MathF.Sin(angle)),
                CraneHalfWidth,
                CraneHalfWidth,
                NextSingle(MinCraneHeight, MaxCraneHeight),
                NextSeed());

            if (IsInside(lot, ContainerClearance) && !lots.Exists(other => other.IsCloserThan(lot,
                    other.Kind == BuildingKind.Crane ? CraneDistance : ContainerClearance)))
            {
                lots.Add(lot);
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

        var direction = GetLongestDirection();
        var across = new Vector2(direction.Y, -direction.X);
        var reach = outline.Max(point => Vector2.Distance(point, outline[0]));

        for (var along = -reach; along < reach; along += alongDistance)
        {
            for (var row = -reach; row < reach; row += rowDistance)
            {
                for (var i = 0; i < stacksPerRow; i++)
                {
                    if (random.NextSingle() > ContainerShare)
                    {
                        continue;
                    }

                    var lot = new Lot(
                        BuildingKind.Containers,
                        outline[0] + direction * along + across * (row + i * acrossDistance),
                        across,
                        ContainerHalfLength,
                        ContainerHalfWidth,
                        ContainerHeight * random.Next(1, MaxStackedContainers + 1),
                        NextSeed());

                    if (IsInside(lot, ContainerClearance) && !lots.Exists(other =>
                            other.Kind != BuildingKind.Containers && other.IsCloserThan(lot, ContainerClearance)))
                    {
                        lots.Add(lot);
                    }
                }
            }
        }
    }

    /// <summary>Puts walls between the gardens and the sidewalk, with a gate in front of every building.</summary>
    public void AddGardenWalls()
    {
        var gates = lots.Select(lot => lot.Center + lot.Front * lot.HalfDepth).ToArray();
        var fronts = lots.Select(lot => lot.Front).ToArray();
        var count = (int)(length / WallLength);

        for (var i = 0; i < count; i++)
        {
            var from = GetPoint(length * i / count);
            var to = GetPoint(length * (i + 1) / count);
            var along = Vector2.Normalize(to - from);
            var front = new Vector2(-along.Y, along.X);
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
                lots.Add(new Lot(
                    BuildingKind.GardenWall,
                    middle,
                    front,
                    Vector2.Distance(from, to) / 2f - Seam,
                    WallHalfThickness,
                    WallHeight,
                    NextSeed()));
            }
        }
    }

    /// <summary>Keeps a way into the courtyard free, also behind the buildings beside it.</summary>
    private bool TryAddPassage(float start, float depth)
    {
        var (from, to) = (GetPoint(start), GetPoint(start + PassageWidth));
        var along = Vector2.Normalize(to - from);
        var front = new Vector2(-along.Y, along.X);
        var passage = new Lot(
            default, (from + to) / 2f - front * (depth / 2f), front, PassageWidth / 2f - Seam, depth / 2f, 0f, 0);

        if (lots.Exists(lot => lot.IsCloserThan(passage, 0f)))
        {
            return false;
        }

        passages.Add(passage);
        return true;
    }

    private bool TryAdd(BuildingKind kind, float start, float width, float depth, BlockRules rules)
    {
        var (from, to) = (GetPoint(start), GetPoint(start + width));

        // Around a corner, the front would be much shorter than its part of the outline.
        if (Vector2.Distance(from, to) < 0.97f * width)
        {
            return false;
        }

        // The block is on the left of its outline.
        var along = Vector2.Normalize(to - from);
        var front = new Vector2(-along.Y, along.X);
        var distance = rules.Setback;

        for (var i = 0; i < outline.Length; i++)
        {
            // Streets that curve into the block push the front back.
            var isBetween = distances[i] > start && distances[i] < start + width;
            distance = MathF.Max(
                distance, isBetween ? rules.Setback - Vector2.Dot(outline[i] - from, front) : 0f);
        }

        // The square makes high buildings rare.
        var share = random.NextSingle();
        var lot = new Lot(
            kind,
            (from + to) / 2f - front * (distance + depth / 2f),
            front,
            Vector2.Distance(from, to) / 2f,
            depth / 2f,
            float.Lerp(rules.MinHeight, rules.MaxHeight, share * share),
            NextSeed());
        var gap = MathF.Max(rules.MinGap - Seam, 0f);

        if (!IsInside(lot, MathF.Min(rules.Setback, rules.MinGap)) ||
            lots.Exists(other => other.IsCloserThan(lot, gap)) ||
            passages.Exists(passage => passage.IsCloserThan(lot, 0f)))
        {
            return false;
        }

        lots.Add(lot);
        return true;
    }

    /// <returns>True if a building is completely inside of the block.</returns>
    private bool IsInside(in Lot lot, float margin)
    {
        for (var i = 0; i < 4; i++)
        {
            var (from, to) = (lot.GetCorner(i), lot.GetCorner((i + 1) % 4));
            var count = (int)MathF.Ceiling(Vector2.Distance(from, to) / CheckDistance);

            for (var j = 0; j < count; j++)
            {
                if (!Contains(Vector2.Lerp(from, to, (float)j / count)))
                {
                    return false;
                }
            }
        }

        // The setback of the front was already considered, so a little less has to be enough.
        foreach (var point in outline)
        {
            if (lot.Contains(point, 0.9f * margin))
            {
                return false;
            }
        }

        return true;
    }

    private bool Contains(Vector2 point)
    {
        var isInside = false;

        for (var (i, last) = (0, outline.Length - 1); i < outline.Length; last = i++)
        {
            var (a, b) = (outline[i], outline[last]);

            if (a.Y > point.Y != b.Y > point.Y && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
            {
                isInside = !isInside;
            }
        }

        return isInside;
    }

    private Vector2 GetLongestDirection()
    {
        var longest = Enumerable.Range(0, outline.Length).MaxBy(i => distances[i + 1] - distances[i]);
        return Vector2.Normalize(outline[(longest + 1) % outline.Length] - outline[longest]);
    }

    /// <param name="distance">The distance along the outline, which may go around it more than once.</param>
    private Vector2 GetPoint(float distance)
    {
        distance %= length;
        var next = Array.FindIndex(distances, value => value > distance);
        var share = (distance - distances[next - 1]) / (distances[next] - distances[next - 1]);

        return Vector2.Lerp(outline[next - 1], outline[next % outline.Length], share);
    }

    private float NextSingle(float minimum, float maximum) => float.Lerp(minimum, maximum, random.NextSingle());

    private uint NextSeed() => (uint)random.Next();
}
