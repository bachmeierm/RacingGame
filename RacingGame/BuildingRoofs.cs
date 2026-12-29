using System.Numerics;
using RacingGame.Rendering;
using RacingGame.Simulation.Buildings;

namespace RacingGame;

/// <summary>Creates the tiled roofs of houses.</summary>
internal static class BuildingRoofs
{
    private const float Overhang = 0.45f;
    private const float Pitch = 0.5f;

    // Steep enough to be recognized from the street.
    private const float FrontGablePitch = 0.9f;

    // How far the corners of a curved roof rise above its eaves.
    private const float CornerRise = 0.45f;

    private static readonly Vector3 SlateColor = new(0.045f, 0.05f, 0.06f);
    private static readonly Vector3 TileColor = new(0.2f, 0.065f, 0.035f);
    private static readonly Vector3 EavesColor = new(0.05f, 0.05f, 0.052f);

    /// <summary>A roof whose ridge runs along the front, so that houses side by side fit together.</summary>
    /// <param name="builder">Receives the roof.</param>
    /// <param name="building">The house.</param>
    /// <param name="wall">The color of the walls.</param>
    public static void AddGable(BuildingMeshBuilder builder, in Building building, Vector3 wall)
    {
        var (width, depth, height) = (building.HalfWidth, building.HalfDepth, building.Height);
        var ridge = height + depth * Pitch;
        var eave = height - Overhang * Pitch;
        var reach = depth + Overhang;
        var color = GetColor(building);

        builder.AddQuad(
            new(-width, eave, reach), new(width, eave, reach), new(width, ridge, 0f), new(-width, ridge, 0f), color);
        builder.AddQuad(
            new(width, eave, -reach), new(-width, eave, -reach), new(-width, ridge, 0f), new(width, ridge, 0f), color);

        // The ends between the walls and the roof, and the overhang from below.
        builder.AddTriangle(new(width, height, depth), new(width, height, -depth), new(width, ridge, 0f), wall);
        builder.AddTriangle(new(-width, height, -depth), new(-width, height, depth), new(-width, ridge, 0f), wall);
        AddEaves(builder, building, sideOverhang: 0f, eave);
    }

    /// <summary>A roof that gets flatter towards its eaves and rises at its corners.</summary>
    /// <param name="builder">Receives the roof.</param>
    /// <param name="center">The middle of the lower side.</param>
    /// <param name="halfWidth">Half of the length of the eaves.</param>
    /// <param name="halfDepth">Half of the distance between both eaves.</param>
    /// <param name="rise">The height of the ridge above the eaves.</param>
    /// <param name="color">The color of the tiles.</param>
    public static void AddCurved(
        BuildingMeshBuilder builder, Vector3 center, float halfWidth, float halfDepth, float rise, Vector3 color)
    {
        const int stepCount = 3;
        ReadOnlySpan<float> columns = [-1f, -0.7f, 0.7f, 1f];

        foreach (var side in (ReadOnlySpan<float>)[-1f, 1f])
        {
            for (var i = 0; i < stepCount; i++)
            {
                for (var j = 0; j < columns.Length - 1; j++)
                {
                    var (left, right) = side > 0f ? (columns[j], columns[j + 1]) : (columns[j + 1], columns[j]);
                    var (a, b) = (GetPoint(left, i, side), GetPoint(right, i, side));
                    var (c, d) = (GetPoint(right, i + 1, side), GetPoint(left, i + 1, side));
                    builder.AddTriangle(a, b, c, color, BuildingSurface.Tiles);
                    builder.AddTriangle(a, c, d, color, BuildingSurface.Tiles);
                }

                // The ends below the curve.
                foreach (var end in (ReadOnlySpan<float>)[-1f, 1f])
                {
                    var (low, high) = (GetPoint(end, i, side), GetPoint(end, i + 1, side));
                    var (lowFoot, highFoot) = (low with { Y = center.Y }, high with { Y = center.Y });

                    if (end * side > 0f)
                    {
                        builder.AddFlat(lowFoot, highFoot, high, low, color * 0.6f);
                    }
                    else
                    {
                        builder.AddFlat(highFoot, lowFoot, low, high, color * 0.6f);
                    }
                }
            }

            // The front edge, which is only visible where the corners rise.
            for (var j = 0; j < columns.Length - 1; j++)
            {
                var (left, right) = side > 0f ? (columns[j], columns[j + 1]) : (columns[j + 1], columns[j]);
                var (a, b) = (GetPoint(left, 0, side), GetPoint(right, 0, side));
                builder.AddFlat(a with { Y = center.Y }, b with { Y = center.Y }, b, a, color * 1.3f);
            }
        }

        builder.AddFlat(
            center + new Vector3(-halfWidth, 0f, -halfDepth), center + new Vector3(halfWidth, 0f, -halfDepth),
            center + new Vector3(halfWidth, 0f, halfDepth), center + new Vector3(-halfWidth, 0f, halfDepth),
            EavesColor);

        // From the eaves at step 0 to the ridge.
        Vector3 GetPoint(float along, int step, float side)
        {
            const float edgeHeight = 0.12f;
            var share = step / (float)stepCount;
            var corner = MathF.Abs(along) == 1f ? CornerRise * (1f - share) * (1f - share) : 0f;

            return center + new Vector3(
                along * halfWidth,
                edgeHeight + corner + (rise - edgeHeight) * share * (0.45f + 0.55f * share),
                side * halfDepth * (1f - share));
        }
    }

    /// <summary>A roof around a square tower that gets flatter towards its eaves and rises at its corners.</summary>
    /// <param name="builder">Receives the roof.</param>
    /// <param name="center">The middle of the lower side.</param>
    /// <param name="inner">Half of the width at the top.</param>
    /// <param name="outer">Half of the width of the eaves.</param>
    /// <param name="rise">The height of the top above the eaves.</param>
    /// <param name="color">The color of the tiles.</param>
    public static void AddSkirt(
        BuildingMeshBuilder builder, Vector3 center, float inner, float outer, float rise, Vector3 color)
    {
        const int stepCount = 3;
        ReadOnlySpan<float> columns = [-1f, -0.7f, 0.7f, 1f];
        ReadOnlySpan<Vector3> sides = [Vector3.UnitZ, Vector3.UnitX, -Vector3.UnitZ, -Vector3.UnitX];

        foreach (var side in sides)
        {
            var along = new Vector3(side.Z, 0f, -side.X);

            for (var i = 0; i < columns.Length - 1; i++)
            {
                for (var j = 0; j < stepCount; j++)
                {
                    var (a, b) = (GetPoint(columns[i], j), GetPoint(columns[i + 1], j));
                    var (c, d) = (GetPoint(columns[i + 1], j + 1), GetPoint(columns[i], j + 1));
                    builder.AddTriangle(a, b, c, color, BuildingSurface.Tiles);
                    builder.AddTriangle(a, c, d, color, BuildingSurface.Tiles);
                }

                var (left, right) = (GetPoint(columns[i], 0), GetPoint(columns[i + 1], 0));
                builder.AddFlat(left with { Y = center.Y }, right with { Y = center.Y }, right, left, color * 1.3f);
            }

            Vector3 GetPoint(float share, int step)
            {
                const float edgeHeight = 0.12f;
                var height = step / (float)stepCount;
                var half = float.Lerp(outer, inner, height);
                var corner = MathF.Abs(share) == 1f ? CornerRise * (1f - height) * (1f - height) : 0f;

                return center + (side + along * share) * half + Vector3.UnitY *
                    (edgeHeight + corner + (rise - edgeHeight) * height * (0.45f + 0.55f * height));
            }
        }

        builder.AddFlat(
            center + new Vector3(-outer, 0f, -outer), center + new Vector3(outer, 0f, -outer),
            center + new Vector3(outer, 0f, outer), center + new Vector3(-outer, 0f, outer), EavesColor);
    }

    /// <summary>A steep roof whose ridge runs from the front to the back.</summary>
    /// <param name="builder">Receives the roof.</param>
    /// <param name="building">The house.</param>
    /// <param name="wall">The color of the walls.</param>
    public static void AddFrontGable(BuildingMeshBuilder builder, in Building building, Vector3 wall)
    {
        var (width, depth, height) = (building.HalfWidth, building.HalfDepth, building.Height);
        var ridge = height + width * FrontGablePitch;
        var color = GetColor(building);

        builder.AddQuad(
            new(width, height, depth), new(width, height, -depth), new(0f, ridge, -depth), new(0f, ridge, depth),
            color);
        builder.AddQuad(
            new(-width, height, -depth), new(-width, height, depth), new(0f, ridge, depth), new(0f, ridge, -depth),
            color);
        builder.AddTriangle(new(-width, height, depth), new(width, height, depth), new(0f, ridge, depth), wall);
        builder.AddTriangle(new(width, height, -depth), new(-width, height, -depth), new(0f, ridge, -depth), wall);
    }

    /// <summary>A roof that slopes to all sides.</summary>
    public static void AddHip(BuildingMeshBuilder builder, in Building building)
    {
        var height = building.Height;
        var (width, depth) = (building.HalfWidth + Overhang, building.HalfDepth + Overhang);
        var rise = MathF.Min(width, depth);
        var ridge = height + rise * Pitch;
        var eave = height - 0.05f;

        // The ends of the ridge.
        var (ridgeX, ridgeZ) = (width - rise, depth - rise);
        Vector3 left = new(-ridgeX, ridge, ridgeZ);
        Vector3 right = new(ridgeX, ridge, -ridgeZ);
        var color = GetColor(building);
        Vector3 a = new(-width, eave, depth);
        Vector3 b = new(width, eave, depth);
        Vector3 c = new(width, eave, -depth);
        Vector3 d = new(-width, eave, -depth);

        if (width >= depth)
        {
            builder.AddQuad(a, b, right, left, color);
            builder.AddTriangle(b, c, right, color, BuildingSurface.Tiles);
            builder.AddQuad(c, d, left, right, color);
            builder.AddTriangle(d, a, left, color, BuildingSurface.Tiles);
        }
        else
        {
            builder.AddTriangle(a, b, left, color, BuildingSurface.Tiles);
            builder.AddQuad(b, c, right, left, color);
            builder.AddTriangle(c, d, right, color, BuildingSurface.Tiles);
            builder.AddQuad(d, a, left, right, color);
        }

        AddEaves(builder, building, Overhang, eave);
    }

    private static Vector3 GetColor(in Building building) =>
        (building.Kind == BuildingKind.College ? SlateColor : TileColor) * (0.75f + building.Seed % 50 / 100f);

    /// <summary>Closes the overhang from below.</summary>
    private static void AddEaves(BuildingMeshBuilder builder, in Building building, float sideOverhang, float height)
    {
        var width = building.HalfWidth + sideOverhang;
        var depth = building.HalfDepth + Overhang;
        builder.AddFlat(
            new(-width, height, -depth), new(width, height, -depth), new(width, height, depth),
            new(-width, height, depth), EavesColor);
    }
}
