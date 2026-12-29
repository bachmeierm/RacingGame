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

    private const float PineHeight = 9f;
    private const float PineCrownStart = 1.5f;
    private const float PineCrownRadius = 1.9f;
    private const float DeadTreeHeight = 6.5f;
    private const float DeadTreeBend = 0.35f;
    private const float BushRadius = 0.95f;
    private const float BushLeafWidth = 0.13f;

    private static readonly Vector3 PineColor = new(0.026f, 0.036f, 0.024f);
    private static readonly Vector3 PineTipColor = new(0.055f, 0.07f, 0.04f);
    private static readonly Vector3 BarkColor = new(0.055f, 0.04f, 0.028f);
    private static readonly Vector3 DeadWoodColor = new(0.13f, 0.115f, 0.1f);
    private static readonly Vector3 BushColor = new(0.024f, 0.03f, 0.014f);
    private static readonly Vector3 BushTipColor = new(0.045f, 0.052f, 0.022f);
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
