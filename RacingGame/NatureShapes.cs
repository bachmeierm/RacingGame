using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Nature;

namespace RacingGame;

/// <summary>Calculates how plants and rocks look. The same number always gives the same shape.</summary>
internal static class NatureShapes
{
    private const float BuriedHeight = 1f;

    // They are drawn thousands of times, so every side counts.
    private const int PineLayerCount = 7;
    private const int PineTipCount = 8;
    private const int BranchCount = 9;
    private const int BushLeafCount = 64;
    private const int OakCrownCount = 7;
    private const int OakLeafCount = 26;
    private const int StreetTreeLeafCount = 20;
    private const int HedgeLeafCount = 60;

    private const float PineHeight = 9f;
    private const float PineCrownStart = 1.5f;
    private const float PineCrownRadius = 1.9f;
    private const float DeadTreeHeight = 6.5f;
    private const float DeadTreeBend = 0.35f;
    private const float BushRadius = 0.95f;
    private const float OakHeight = 7.4f;
    private const float OakForkHeight = 2.5f;
    private const float OakCrownRadius = 1.75f;
    private const float StreetTreeForkHeight = 2.4f;
    private const float StreetTreeCrownRadius = 1.05f;
    private const int StreetTreeCrownCount = 4;
    private const float PalmHeight = 7.5f;
    private const float PalmBend = 0.9f;
    private const int FrondCount = 13;
    private const float FrondLength = 3.1f;
    private const float FrondHalfWidth = 0.34f;
    private const float BushLeafWidth = 0.13f;
    private const int IvyLeafCount = 150;
    private const float IvyHalfWidth = 1.15f;

    private static readonly Vector3 PineColor = new(0.026f, 0.036f, 0.024f);
    private static readonly Vector3 PineTipColor = new(0.055f, 0.07f, 0.04f);
    private static readonly Vector3 BarkColor = new(0.055f, 0.04f, 0.028f);
    private static readonly Vector3 DeadWoodColor = new(0.13f, 0.115f, 0.1f);
    private static readonly Vector3 BushColor = new(0.024f, 0.03f, 0.014f);
    private static readonly Vector3 BushTipColor = new(0.045f, 0.052f, 0.022f);
    private static readonly Vector3 OakColor = new(0.03f, 0.042f, 0.016f);
    private static readonly Vector3 OakTipColor = new(0.075f, 0.085f, 0.026f);
    private static readonly Vector3 PalmBarkColor = new(0.12f, 0.095f, 0.07f);
    private static readonly Vector3 FrondColor = new(0.035f, 0.06f, 0.022f);
    private static readonly Vector3 FrondTipColor = new(0.075f, 0.1f, 0.035f);
    private static readonly Vector3 RockColor = new(0.17f, 0.13f, 0.105f);

    /// <param name="kind">What to create.</param>
    /// <param name="variant">Less than <see cref="PlacedNature.VariantCount"/>.</param>
    public static NatureShape Create(NatureKind kind, int variant)
    {
        var builder = new Builder();
        var random = new Random(variant + 1);

        switch (kind)
        {
            case NatureKind.Pine:
                AddPine(builder, random);
                break;

            case NatureKind.DeadTree:
                AddDeadTree(builder, random);
                break;

            case NatureKind.Bush:
                AddBush(builder, random);
                break;

            case NatureKind.Palm:
                AddPalm(builder, random);
                break;

            case NatureKind.Oak:
                AddOak(builder, random);
                break;

            case NatureKind.StreetTree:
                AddStreetTree(builder, random);
                break;

            case NatureKind.Hedge:
                AddHedge(builder, random);
                break;

            case NatureKind.Ivy:
                AddIvy(builder, random);
                break;

            case NatureKind.Rock:
                builder.AddFaceted(RockShape.CreateCorners(variant), RockColor);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, message: null);
        }

        return builder.Build();
    }

    /// <summary>A trunk below layers of branches, each of them a star that hangs down.</summary>
    private static void AddPine(Builder builder, Random random)
    {
        builder.AddTube(
            Vector3.UnitY * -BuriedHeight, Vector3.UnitY * (PineHeight * 0.6f), 0.22f, 0.08f, sideCount: 5, BarkColor);

        for (var i = 0; i < PineLayerCount; i++)
        {
            var progress = i / (float)PineLayerCount;
            var bottom = float.Lerp(PineCrownStart, PineHeight, progress);
            var height = PineHeight / PineLayerCount * 1.7f;
            var radius = PineCrownRadius * MathF.Pow(1f - progress, 0.85f) * Vary(random, 0.12f);
            var lean = new Vector3(Vary(random, 0.12f) - 1f, 0f, Vary(random, 0.12f) - 1f);
            var top = new Vector3(0f, MathF.Min(bottom + height, PineHeight), 0f) + lean * 0.5f;

            AddPineLayer(builder, random, bottom, top, radius, random.NextSingle() * MathF.Tau);
        }
    }

    private static void AddPineLayer(
        Builder builder,
        Random random,
        float bottom,
        Vector3 top,
        float radius,
        float turn)
    {
        const int cornerCount = PineTipCount * 2;
        Span<Vector3> corners = stackalloc Vector3[cornerCount];

        for (var i = 0; i < cornerCount; i++)
        {
            var isTip = i % 2 == 0;
            var (sine, cosine) = MathF.SinCos(turn + i * MathF.Tau / cornerCount);
            var distance = radius * (isTip ? Vary(random, 0.2f) : 0.55f);
            var height = bottom + (isTip ? -0.12f * radius * random.NextSingle() : 0.22f * radius);
            corners[i] = new Vector3(cosine * distance, height, -sine * distance);
        }

        // Seen from below, a flat star closes the layer.
        var center = new Vector3(0f, bottom + 0.35f * radius, 0f);

        for (var i = 0; i < cornerCount; i++)
        {
            var (a, b) = (corners[i], corners[(i + 1) % cornerCount]);
            var (colorA, colorB) = i % 2 == 0 ? (PineTipColor, PineColor) : (PineColor, PineTipColor);
            builder.AddTriangle(top, a, b, PineColor, colorA, colorB);
            builder.AddTriangle(center, b, a, PineColor * 0.5f, colorB * 0.5f, colorA * 0.5f);
        }
    }

    /// <summary>A bent trunk with bare branches that divide once.</summary>
    private static void AddDeadTree(Builder builder, Random random)
    {
        const int segmentCount = 4;
        Span<Vector3> trunk = stackalloc Vector3[segmentCount + 1];
        trunk[0] = Vector3.UnitY * -BuriedHeight;

        for (var i = 1; i <= segmentCount; i++)
        {
            trunk[i] = new Vector3(
                (random.NextSingle() - 0.5f) * 2f * DeadTreeBend,
                DeadTreeHeight * i / segmentCount,
                (random.NextSingle() - 0.5f) * 2f * DeadTreeBend);
            builder.AddTube(
                trunk[i - 1], trunk[i], GetTrunkRadius(i - 1), GetTrunkRadius(i), sideCount: 5, DeadWoodColor);
        }

        for (var i = 0; i < BranchCount; i++)
        {
            var place = float.Lerp(1.3f, segmentCount - 0.2f, i / (float)BranchCount);
            var segment = (int)place;
            var start = Vector3.Lerp(trunk[segment], trunk[segment + 1], place - segment);

            // Neighboring branches point into very different directions.
            var (sine, cosine) = MathF.SinCos(i * 2.4f + random.NextSingle());
            var length = float.Lerp(2.4f, 0.9f, place / segmentCount) * Vary(random, 0.25f);
            var middle = start + new Vector3(cosine, 0.45f * Vary(random, 0.5f), sine) * (length * 0.5f);
            var end = middle + new Vector3(cosine, 0.9f * Vary(random, 0.5f), sine) * (length * 0.5f);
            var twig = middle + new Vector3(cosine - sine, 0.7f, sine + cosine) * (length * 0.3f);

            builder.AddTube(start, middle, 0.075f, 0.045f, sideCount: 3, DeadWoodColor);
            builder.AddTube(middle, end, 0.045f, 0.012f, sideCount: 3, DeadWoodColor);
            builder.AddTube(middle, twig, 0.035f, 0.012f, sideCount: 3, DeadWoodColor);
        }

        static float GetTrunkRadius(int corner) => float.Lerp(0.24f, 0.04f, corner / (float)segmentCount);
    }

    /// <summary>Pointed leaves that grow from the middle in all directions except down.</summary>
    private static void AddBush(Builder builder, Random random)
    {
        for (var i = 0; i < BushLeafCount; i++)
        {
            // The golden angle spreads the leaves evenly without visible rows.
            var (sine, cosine) = MathF.SinCos(i * 2.4f + random.NextSingle() * 0.5f);
            var height = float.Lerp(-0.1f, 0.95f, (i + random.NextSingle()) / BushLeafCount);
            var beside = MathF.Sqrt(1f - height * height);
            var direction = new Vector3(cosine * beside, height, sine * beside);
            var across = Vector3.Normalize(Vector3.Cross(direction, GetRandomDirection(random)));
            var length = BushRadius * Vary(random, 0.3f);
            var start = direction * (length * 0.1f);
            var middle = direction * (length * 0.6f);
            var tip = direction * length - Vector3.UnitY * (length * 0.12f);
            var (left, right) = (middle - across * BushLeafWidth, middle + across * BushLeafWidth);

            // Lit like a round bush. With their own normals, neighboring leaves would flicker between light and dark.
            builder.AddLeaf(start, left, tip, right, direction, BushColor * 0.35f, BushColor, BushTipColor);
        }
    }

    /// <summary>A short trunk that divides into branches, each of them with a ball of leaves.</summary>
    private static void AddOak(Builder builder, Random random)
    {
        var fork = new Vector3(0f, OakForkHeight, 0f);
        builder.AddTube(Vector3.UnitY * -BuriedHeight, fork, 0.3f, 0.2f, sideCount: 6, BarkColor);

        for (var i = 0; i < OakCrownCount; i++)
        {
            // The last ones are in the middle above the others.
            var isTop = i >= OakCrownCount - 2;
            var (sine, cosine) = MathF.SinCos(i * 2.4f + random.NextSingle() * 0.6f);
            var distance = isTop ? 0.7f : 2f * Vary(random, 0.2f);
            var height = (isTop ? OakHeight - 1.6f : OakForkHeight + 1.7f) * Vary(random, 0.12f);
            var center = new Vector3(cosine * distance, height, sine * distance);
            builder.AddTube(fork, center, 0.12f, 0.05f, sideCount: 4, BarkColor);
            AddCrown(builder, random, center, OakCrownRadius * Vary(random, 0.18f), OakLeafCount);
        }
    }

    /// <summary>A slender trunk below a few balls of leaves.</summary>
    private static void AddStreetTree(Builder builder, Random random)
    {
        var fork = new Vector3(0f, StreetTreeForkHeight, 0f);
        builder.AddTube(Vector3.UnitY * -BuriedHeight, fork, 0.13f, 0.09f, sideCount: 5, BarkColor);

        for (var i = 0; i < StreetTreeCrownCount; i++)
        {
            // The last one is above the others.
            var isTop = i == StreetTreeCrownCount - 1;
            var (sine, cosine) = MathF.SinCos(i * 2.1f + random.NextSingle() * 0.5f);
            var distance = isTop ? 0.1f : 0.65f * Vary(random, 0.2f);
            var height = StreetTreeForkHeight + (isTop ? 2.1f : 1.05f) * Vary(random, 0.12f);
            var center = new Vector3(cosine * distance, height, sine * distance);
            builder.AddTube(fork, center, 0.06f, 0.03f, sideCount: 3, BarkColor);
            AddCrown(builder, random, center, StreetTreeCrownRadius * Vary(random, 0.12f), StreetTreeLeafCount);
        }
    }

    /// <summary>A dark box with leaves on its sides and its top.</summary>
    private static void AddHedge(Builder builder, Random random)
    {
        var halfSize = new Vector3(1.02f, 0.55f, 0.28f);
        var center = new Vector3(0f, 0.4f, 0f);
        ReadOnlySpan<Vector3> normals =
            [Vector3.UnitZ, Vector3.UnitY, -Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, -Vector3.UnitX];

        foreach (var normal in normals)
        {
            var (up, across) = GetSide(normal);
            var (a, b) = (across * halfSize, up * halfSize);
            var middle = center + normal * halfSize;
            var (c0, c1, c2, c3) = (middle - a - b, middle + a - b, middle + a + b, middle - a + b);
            var color = BushColor * 0.5f;
            builder.AddTriangle(c0, c1, c2, color, color, color);
            builder.AddTriangle(c0, c2, c3, color, color, color);
        }

        for (var i = 0; i < HedgeLeafCount; i++)
        {
            // The ends touch the next piece, so they need fewer leaves.
            var normal = normals[i % 12 < 10 ? i % 2 + i / 2 % 2 * 2 : 4 + i % 2];
            var (up, across) = GetSide(normal);
            var place = across * (random.NextSingle() * 2f - 1f) + up * (random.NextSingle() * 2f - 1f) + normal;
            var middle = center + place * halfSize;
            var size = 0.17f * Vary(random, 0.3f);
            var shade = float.Lerp(0.55f, 1f, (middle.Y - center.Y) / halfSize.Y * 0.5f + 0.5f);
            AddFlatLeaf(builder, random, middle, normal, size, BushTipColor * (shade * Vary(random, 0.25f)));
        }

        static (Vector3 Up, Vector3 Across) GetSide(Vector3 normal)
        {
            var up = normal.Y == 0f ? Vector3.UnitY : -Vector3.UnitZ;

            return (up, Vector3.Cross(up, normal));
        }
    }

    /// <summary>Leaves on a wall that is one meter high, fewer of them at the top.</summary>
    private static void AddIvy(Builder builder, Random random)
    {
        var lean = (random.NextSingle() - 0.5f) * 0.6f;

        for (var i = 0; i < IvyLeafCount; i++)
        {
            var height = MathF.Pow((i + random.NextSingle()) / IvyLeafCount, 1.2f);
            var halfWidth = IvyHalfWidth * (1f - 0.55f * height) * Vary(random, 0.25f);
            var x = (random.NextSingle() * 2f - 1f) * halfWidth + lean * height;
            var middle = new Vector3(x, height - 0.05f, 0.012f + random.NextSingle() * 0.012f);
            var color = Vector3.Lerp(OakColor, OakTipColor, random.NextSingle());
            AddFlatLeaf(builder, random, middle, Vector3.UnitZ, 0.1f * Vary(random, 0.3f), color);
        }
    }

    /// <summary>A leaf that points in a random direction along a surface and stands out from it a little.</summary>
    private static void AddFlatLeaf(
        Builder builder, Random random, Vector3 middle, Vector3 normal, float size, Vector3 color)
    {
        var across = Vector3.Normalize(Vector3.Cross(normal, GetRandomDirection(random)));
        var up = Vector3.Cross(normal, across);
        var lift = normal * (size * 0.3f);
        builder.AddFrontLeaf(
            middle - up * size,
            middle - across * size + lift,
            middle + up * size,
            middle + across * size + lift,
            normal,
            color * 0.6f,
            color,
            color);
    }

    /// <summary>Overlapping leaves on a ball.</summary>
    private static void AddCrown(Builder builder, Random random, Vector3 center, float radius, int leafCount)
    {
        for (var i = 0; i < leafCount; i++)
        {
            var (sine, cosine) = MathF.SinCos(i * 2.4f + random.NextSingle() * 0.5f);
            var height = float.Lerp(-0.85f, 1f, (i + random.NextSingle()) / leafCount);
            var beside = MathF.Sqrt(MathF.Max(1f - height * height, 0f));
            var direction = new Vector3(cosine * beside, height, sine * beside);
            var across = Vector3.Normalize(Vector3.Cross(direction, GetRandomDirection(random)));
            var up = Vector3.Cross(across, direction);
            var middle = center + direction * (radius * Vary(random, 0.12f));
            var size = radius * 0.5f * Vary(random, 0.25f);

            // Lit like a ball, and darker below.
            var color = Vector3.Lerp(OakColor * 0.6f, OakTipColor, height * 0.5f + 0.5f);
            // Only visible from outside, because hundreds of them stand in a park.
            builder.AddFrontLeaf(
                middle - up * size, middle + across * size, middle + up * size - direction * (0.4f * size),
                middle - across * size, direction, color * 0.7f, color, color);
        }
    }

    /// <summary>A trunk that leans a little below fronds that rise and then hang down.</summary>
    private static void AddPalm(Builder builder, Random random)
    {
        const int segmentCount = 5;
        var lean = new Vector3(random.NextSingle() - 0.5f, 0f, random.NextSingle() - 0.5f) * (2f * PalmBend);
        var previous = Vector3.UnitY * -BuriedHeight;

        for (var i = 1; i <= segmentCount; i++)
        {
            var share = i / (float)segmentCount;
            var next = new Vector3(0f, PalmHeight * share, 0f) + lean * (share * share);
            var radius = float.Lerp(0.2f, 0.13f, share);
            builder.AddTube(previous, next, radius + 0.02f, radius, sideCount: 6, PalmBarkColor);
            previous = next;
        }

        for (var i = 0; i < FrondCount; i++)
        {
            var (sine, cosine) = MathF.SinCos(i * 2.4f + random.NextSingle() * 0.4f);

            // The inner fronds stand upright, the outer ones hang.
            var rise = float.Lerp(-0.1f, 1f, i / (FrondCount - 1f));
            AddFrond(builder, previous, new Vector3(cosine, 0f, sine), rise);
        }
    }

    private static void AddFrond(Builder builder, Vector3 start, Vector3 direction, float rise)
    {
        const int segmentCount = 4;
        var across = Vector3.Cross(direction, Vector3.UnitY) * FrondHalfWidth;
        var (previous, previousWidth) = (start, 0.3f);

        for (var i = 1; i <= segmentCount; i++)
        {
            var share = i / (float)segmentCount;
            var next = start + (direction * share + Vector3.UnitY * (share * (rise - 1.25f * share))) * FrondLength;
            var width = i == segmentCount ? 0.05f : 1f - 0.35f * share;
            var normal = Vector3.Normalize(Vector3.Cross(across, next - previous));
            var color = Vector3.Lerp(FrondColor, FrondTipColor, share);

            // The halves form a roof, like the leaflets of a real frond.
            foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
            {
                var drop = Vector3.UnitY * -0.16f;
                builder.AddLeaf(
                    previous,
                    previous + across * (side * previousWidth) + drop * previousWidth,
                    next + across * (side * width) + drop * width,
                    next,
                    normal,
                    color * 0.7f,
                    color,
                    color);
            }

            (previous, previousWidth) = (next, width);
        }
    }

    private static Vector3 GetRandomDirection(Random random) => Vector3.Normalize(new Vector3(
        random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f));

    /// <returns>A random factor around 1.</returns>
    private static float Vary(Random random, float amount) => 1f + (random.NextSingle() * 2f - 1f) * amount;

    /// <summary>Collects triangles.</summary>
    private sealed class Builder
    {
        private readonly List<MeshVertex> vertices = [];

        public NatureShape Build() =>
            new([.. vertices], [.. Enumerable.Range(0, vertices.Count).Select(index => (ushort)index)]);

        /// <summary>Adds a triangle whose corners are counterclockwise when seen from the front.</summary>
        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 colorA, Vector3 colorB, Vector3 colorC)
        {
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            vertices.Add(new MeshVertex(a, normal, colorA));
            vertices.Add(new MeshVertex(b, normal, colorB));
            vertices.Add(new MeshVertex(c, normal, colorC));
        }

        /// <summary>Adds a flat leaf that is visible from both sides.</summary>
        public void AddLeaf(
            Vector3 start,
            Vector3 left,
            Vector3 tip,
            Vector3 right,
            Vector3 normal,
            Vector3 startColor,
            Vector3 sideColor,
            Vector3 tipColor)
        {
            var a = new MeshVertex(start, normal, startColor);
            var b = new MeshVertex(right, normal, sideColor);
            var c = new MeshVertex(tip, normal, tipColor);
            var d = new MeshVertex(left, normal, sideColor);
            vertices.AddRange([a, b, c, a, c, d, a, c, b, a, d, c]);
        }

        /// <summary>Adds a leaf that is only visible from the side of its normal.</summary>
        public void AddFrontLeaf(
            Vector3 start,
            Vector3 left,
            Vector3 tip,
            Vector3 right,
            Vector3 normal,
            Vector3 startColor,
            Vector3 sideColor,
            Vector3 tipColor)
        {
            var a = new MeshVertex(start, normal, startColor);
            var b = new MeshVertex(right, normal, sideColor);
            var c = new MeshVertex(tip, normal, tipColor);
            var d = new MeshVertex(left, normal, sideColor);
            vertices.AddRange([a, b, c, a, c, d]);
        }

        /// <summary>Adds a deformed <see cref="Icosphere"/>.</summary>
        public void AddFaceted(ReadOnlySpan<Vector3> corners, Vector3 color)
        {
            for (var i = 0; i < Icosphere.Indices.Length; i += 3)
            {
                AddTriangle(
                    corners[Icosphere.Indices[i]],
                    corners[Icosphere.Indices[i + 1]],
                    corners[Icosphere.Indices[i + 2]],
                    color,
                    color,
                    color);
            }
        }

        /// <summary>Adds the sides of a piece of wood. Its ends stay open, because nobody sees them.</summary>
        public void AddTube(
            Vector3 start,
            Vector3 end,
            float startRadius,
            float endRadius,
            int sideCount,
            Vector3 color)
        {
            var along = Vector3.Normalize(end - start);
            var reference = MathF.Abs(along.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY;
            var right = Vector3.Normalize(Vector3.Cross(along, reference));
            var up = Vector3.Cross(right, along);

            for (var i = 0; i < sideCount; i++)
            {
                var from = GetDirection(i);
                var to = GetDirection(i + 1);
                var (a, b) = (start + from * startRadius, start + to * startRadius);
                var (c, d) = (end + to * endRadius, end + from * endRadius);
                AddTriangle(a, b, c, color, color, color);
                AddTriangle(a, c, d, color, color, color);
            }

            // Counterclockwise around the direction of the tube.
            Vector3 GetDirection(int side)
            {
                var (sine, cosine) = MathF.SinCos(side * MathF.Tau / sideCount);
                return up * cosine - right * sine;
            }
        }
    }
}
